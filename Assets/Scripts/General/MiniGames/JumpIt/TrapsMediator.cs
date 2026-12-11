using System.Collections.Generic;
using Fusion;
using General.Bullet;
using General.Match;
using General.Match.PlayerPlacement;
using General.Match.StateManagement;
using General.MiniGames;
using General.Player;
using UnityEngine;

namespace General.MiniGames.JumpIt
{
    public class TrapsMediator : NetworkBehaviour
    {
        private enum Phase
        {
            Prepare,
            Running,
            Finished,
        }

        [SerializeField] private ActionTimer _actionTimer;
        [SerializeField] private JumpItTrapBase[] _traps;
        [SerializeField] private float _prepareDelay = 3f;
        [SerializeField] private float _standOffset = 0.55f;
        [SerializeField] private float _finishDelay = 1.5f;

        [Networked] private Phase CurrentPhase { get; set; }
        [Networked] private TickTimer PrepareTimer { get; set; }
        [Networked, OnChangedRender(nameof(OnMatchOverChanged))]
        private NetworkBool MatchOver { get; set; }

        private readonly List<NetworkId> _bulletHits = new();

        private PlatformDissolver _dissolver;
        private readonly Dictionary<PlayerType, int> _finalRanking = new();

        private int _lastTrapIndex = -1;
        private bool _standsBound;
        private bool _hooked;
        private bool _matchEnded;
        private bool _finishRequested;
        private bool _resultScheduled;
        private bool _shutDown;
        private TickTimer _resultTimer;

        public static TrapsMediator Instance { get; private set; }


        private void Awake()
        {
            Instance = this;
            PlayerControlMode.SetJumpOnly(true);
            PlayerControlMode.SetMatchLocked(false);
        }


        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            ShutdownMode();
        }


        public override void Spawned()
        {
            Hook();
            CacheDissolver();

            if (!HasStateAuthority)
                return;

            ResetRound();
            CurrentPhase = Phase.Prepare;
            PrepareTimer = TickTimer.CreateFromSeconds(Runner, _prepareDelay);

            BulletMediator.OnHitTarget += OnBulletHit;
        }


        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ShutdownMode();
            base.Despawned(runner, hasState);
        }


        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            if (GamePause.IsPaused)
            {
                PrepareTimer = GamePause.Hold(Runner, PrepareTimer);
                _resultTimer = GamePause.Hold(Runner, _resultTimer);

                if (CurrentPhase == Phase.Prepare && !_resultScheduled)
                    BindStands();

                return;
            }

            if (_resultScheduled)
            {
                if (!_matchEnded && _resultTimer.Expired(Runner))
                    PublishResult();
                return;
            }

            if (_matchEnded)
                return;

            ConsumeBulletHits();
            TryFinishBecauseEliminated();

            switch (CurrentPhase)
            {
                case Phase.Prepare:
                    if (PrepareTimer.Expired(Runner))
                        CurrentPhase = Phase.Running;
                    break;

                case Phase.Running:
                    if (_actionTimer == null || !_actionTimer.IsMatchRunning(Runner))
                    {
                        CurrentPhase = Phase.Finished;
                        EndMatch();
                        break;
                    }

                    if (IsAnyTrapBusy())
                        break;

                    TryActivateRandomTrap();
                    break;
            }
        }


        private void OnMatchOverChanged()
        {
            PlayerControlMode.SetMatchLocked(MatchOver);
        }


        private void OnBulletHit(NetworkId target, NetworkId owner)
        {
            if (!HasStateAuthority || _matchEnded || _resultScheduled)
                return;

            if (!_bulletHits.Contains(target))
                _bulletHits.Add(target);
        }


        private void OnAnyoneEliminated()
        {
            if (!HasStateAuthority || _matchEnded || _resultScheduled)
                return;

            if (EveryoneEliminated())
                _finishRequested = true;
        }


        private void TryFinishBecauseEliminated()
        {
            if (!_finishRequested || _matchEnded || _resultScheduled)
                return;

            _finishRequested = false;

            if (_actionTimer != null)
                _actionTimer.ForceFinish();
            else
                EndMatch();
        }


        private void EndMatch()
        {
            if (_matchEnded || _resultScheduled || !HasStateAuthority)
                return;

            _resultScheduled = true;
            _finalRanking.Clear();

            foreach (KeyValuePair<PlayerType, int> score in BuildRanking())
                _finalRanking.Add(score.Key, score.Value);

            CurrentPhase = Phase.Finished;
            MatchOver = true;
            PlayerControlMode.SetMatchLocked(true);
            StopAllTraps();
            _resultTimer = TickTimer.CreateFromSeconds(Runner, _finishDelay);
        }


        private void PublishResult()
        {
            if (_matchEnded || !HasStateAuthority)
                return;

            _matchEnded = true;
            VictoryNotifier.Notify(_finalRanking);
        }


        private void ConsumeBulletHits()
        {
            for (int i = 0; i < _bulletHits.Count; i++)
            {
                if (!Runner.TryFindObject(_bulletHits[i], out NetworkObject obj))
                    continue;

                if (obj.TryGetComponent(out PlayerMovement movement))
                    movement.JumpItEliminate();
            }

            _bulletHits.Clear();
        }


        private void ResetRound()
        {
            foreach (PlayerMovement movement in PlayerMovement.All)
            {
                if (movement != null)
                    movement.JumpItReset();
            }

            _standsBound = false;
        }


        private void BindStands()
        {
            if (_standsBound)
                return;

            if (SpawnCoordinator.Instance != null && !SpawnCoordinator.Instance.IsPlacementComplete)
                return;

            CacheDissolver();

            if (ParticipantRegistry.Instance == null)
                return;

            foreach (NetworkObject player in ParticipantRegistry.Instance.Participants)
            {
                if (player == null || !player.TryGetComponent(out PlayerMovement movement))
                    continue;

                movement.JumpItBind(NearestPlatform(player.transform.position));
            }

            _standsBound = true;
        }


        private int NearestPlatform(Vector3 position)
        {
            if (_dissolver == null || _dissolver.PlatformCount == 0)
                return 0;

            int nearest = 0;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < _dissolver.PlatformCount; i++)
            {
                Transform platform = _dissolver.GetPlatform(i);

                if (platform == null)
                    continue;

                float distance = (platform.position - position).sqrMagnitude;

                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearest = i;
            }

            return nearest;
        }


        private Dictionary<PlayerType, int> BuildRanking()
        {
            var rate = new Dictionary<PlayerType, int>();

            if (ParticipantRegistry.Instance == null)
                return rate;

            foreach (NetworkObject obj in ParticipantRegistry.Instance.Participants)
            {
                if (obj == null)
                    continue;

                if (!obj.TryGetComponent(out PlayerMovement movement) || !movement.JumpItWasPlaced)
                    continue;

                if (!obj.TryGetComponent(out PlayerAvatar avatar))
                    continue;

                rate[avatar.PlayerType] = movement.JumpItSurvivalMillis();
            }

            return rate;
        }


        private bool EveryoneEliminated()
        {
            int placed = 0;
            int alive = 0;

            foreach (PlayerMovement movement in PlayerMovement.All)
            {
                if (movement == null || !movement.JumpItWasPlaced)
                    continue;

                placed++;
                if (!movement.JumpItIsEliminated)
                    alive++;
            }

            return placed > 0 && alive == 0;
        }


        private void StopAllTraps()
        {
            if (_traps == null)
                return;

            foreach (JumpItTrapBase trap in _traps)
            {
                if (trap != null)
                    trap.StopImmediate();
            }
        }


        private bool IsAnyTrapBusy()
        {
            if (_traps == null)
                return false;

            foreach (JumpItTrapBase trap in _traps)
            {
                if (trap == null || !IsTrapSpawned(trap))
                    continue;

                if (trap.IsBusy)
                    return true;
            }

            return false;
        }


        private bool TryActivateRandomTrap()
        {
            if (_traps == null || _traps.Length == 0)
                return false;

            int startIndex = Random.Range(0, _traps.Length);

            for (int offset = 0; offset < _traps.Length; offset++)
            {
                int index = (startIndex + offset) % _traps.Length;

                if (index == _lastTrapIndex && _traps.Length > 1)
                    continue;

                JumpItTrapBase trap = _traps[index];
                if (trap == null || !IsTrapSpawned(trap))
                    continue;

                if (trap.TryActivateTrap())
                {
                    _lastTrapIndex = index;
                    return true;
                }
            }

            return false;
        }


        private void Hook()
        {
            if (_hooked)
                return;

            _hooked = true;
            PlayerMovement.Eliminated += OnAnyoneEliminated;

            if (_actionTimer != null)
                _actionTimer.OnFinish += EndMatch;
        }


        private void ShutdownMode()
        {
            if (_shutDown)
                return;

            _shutDown = true;

            if (_hooked)
            {
                _hooked = false;
                PlayerMovement.Eliminated -= OnAnyoneEliminated;

                if (_actionTimer != null)
                    _actionTimer.OnFinish -= EndMatch;
            }

            BulletMediator.OnHitTarget -= OnBulletHit;
            PlayerControlMode.SetJumpOnly(false);
            PlayerControlMode.SetMatchLocked(false);

            foreach (PlayerMovement movement in PlayerMovement.All)
            {
                if (movement != null)
                    movement.JumpItRestoreVisual();
            }
        }


        private void CacheDissolver()
        {
            if (_dissolver != null || _traps == null)
                return;

            foreach (JumpItTrapBase trap in _traps)
            {
                if (trap is PlatformDissolver dissolver)
                {
                    _dissolver = dissolver;
                    return;
                }
            }
        }


        private static bool IsTrapSpawned(JumpItTrapBase trap)
        {
            return trap.Object != null && trap.Object.IsValid;
        }
    }
}
