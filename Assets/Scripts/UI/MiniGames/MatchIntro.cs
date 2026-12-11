using Fusion;
using General.Match.PlayerPlacement;
using General.Match.StateManagement;
using General.Player;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace UI.MiniGames
{
    /// <summary>
    /// Host starts the intro and the game-over banner.
    /// Everyone else plays the same frame from the shared simulation tick.
    /// </summary>
    public class MatchIntro : NetworkBehaviour
    {
        private enum Phase
        {
            Idle,
            Countdown,
            Live,
            GameOver,
            Complete,
        }

        [SerializeField] private SlideDigitText _digit;
        [SerializeField] private CenterPopText _banner;
        [SerializeField, Min(1)] private int _countFrom = 3;
        [SerializeField] private string _goText = "GO!";
        [SerializeField] private string _gameOverText = "Game Over!";

        [Networked] private Phase CurrentPhase { get; set; }
        [Networked] private int AnchorTick { get; set; }

        private Phase _trackedPhase;
        private int _trackedAnchor = int.MinValue;
        private float _lastSimElapsed;
        private float _lastSimUnscaled;
        private bool _readyForLobby;
        private bool _lobbyNotified;

        public static MatchIntro Instance { get; private set; }
        public static event Action GameOverFinished;


        private void Awake()
        {
            transform.SetAsLastSibling();
        }


        public override void Spawned()
        {
            Instance = this;
            VictoryNotifier.OnVictory += OnVictory;

            if (HasStateAuthority && CurrentPhase == Phase.Idle)
                TryBeginCountdown();
        }


        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            VictoryNotifier.OnVictory -= OnVictory;

            if (Instance == this)
                Instance = null;

            base.Despawned(runner, hasState);
        }


        private void OnDestroy()
        {
            VictoryNotifier.OnVictory -= OnVictory;

            if (Instance == this)
                Instance = null;
        }


        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            if (CurrentPhase == Phase.Idle)
            {
                TryBeginCountdown();
                return;
            }

            if (CurrentPhase == Phase.Countdown)
            {
                if (!GamePause.IsPaused)
                    GamePause.SetPaused(true);

                if (SimElapsed() >= CountdownLength())
                {
                    CurrentPhase = Phase.Live;
                    GamePause.SetPaused(false);
                }

                return;
            }

            if (CurrentPhase != Phase.GameOver)
                return;

            if (!GamePause.IsPaused)
                GamePause.SetPaused(true);

            float duration = _banner != null ? _banner.Duration : 0f;
            if (SimElapsed() < duration)
                return;

            CurrentPhase = Phase.Complete;
            _readyForLobby = true;
        }


        private void Update()
        {
            if (!_readyForLobby || _lobbyNotified)
                return;

            _lobbyNotified = true;
            GameOverFinished?.Invoke();
        }


        public override void Render()
        {
            switch (CurrentPhase)
            {
                case Phase.Countdown:
                    ApplyCountdown(VisualElapsed());
                    break;

                case Phase.GameOver:
                    if (_digit != null)
                        _digit.Hide();

                    if (_banner != null)
                    {
                        _banner.SetText(_gameOverText);
                        _banner.Apply(VisualElapsed());
                    }
                    break;

                default:
                    HideAll();
                    break;
            }
        }


        private void OnVictory(Dictionary<PlayerType, int> _)
        {
            if (!HasStateAuthority)
                return;

            if (CurrentPhase == Phase.GameOver || CurrentPhase == Phase.Complete)
                return;

            if (GamePauseState.Instance != null)
                GamePause.SetPaused(true);

            AnchorTick = Runner.Tick;
            CurrentPhase = Phase.GameOver;
        }


        private void TryBeginCountdown()
        {
            if (Runner == null || !Runner.IsRunning || GamePauseState.Instance == null)
                return;

            if (!GamePause.IsPaused)
                GamePause.SetPaused(true);

            SpawnCoordinator coordinator = SpawnCoordinator.Instance;
            if (coordinator != null && !coordinator.IsPlacementComplete)
                return;

            AnchorTick = Runner.Tick;
            CurrentPhase = Phase.Countdown;
        }


        private void ApplyCountdown(float elapsed)
        {
            float step = _digit != null ? _digit.StepDuration : 0f;
            float digitsSpan = step * _countFrom;

            if (_digit != null && step > 0f && elapsed < digitsSpan)
            {
                int index = Mathf.Clamp(Mathf.FloorToInt(elapsed / step), 0, _countFrom - 1);
                if (_banner != null)
                    _banner.Hide();

                _digit.Apply((_countFrom - index).ToString(), elapsed - index * step);
                return;
            }

            if (_digit != null)
                _digit.Hide();

            if (_banner == null)
                return;

            _banner.SetText(_goText);
            _banner.Apply(elapsed - digitsSpan);
        }


        private float CountdownLength()
        {
            float digits = (_digit != null ? _digit.StepDuration : 0f) * _countFrom;
            float banner = _banner != null ? _banner.Duration : 0f;
            return digits + banner;
        }


        private float SimElapsed()
        {
            if (Runner == null || CurrentPhase == Phase.Idle)
                return 0f;

            int ticks = Runner.Tick - AnchorTick;
            if (ticks < 0)
                ticks = 0;

            return ticks * Runner.DeltaTime;
        }


        private float VisualElapsed()
        {
            float sim = SimElapsed();
            float now = Time.unscaledTime;

            if (_trackedPhase != CurrentPhase || _trackedAnchor != AnchorTick)
            {
                _trackedPhase = CurrentPhase;
                _trackedAnchor = AnchorTick;
                _lastSimElapsed = sim;
                _lastSimUnscaled = now;
                return sim;
            }

            float predicted = _lastSimElapsed + (now - _lastSimUnscaled);
            if (sim > _lastSimElapsed + 0.0001f)
            {
                _lastSimElapsed = sim;
                _lastSimUnscaled = now;
                predicted = sim;
            }

            float lead = Runner != null ? Mathf.Max(0.02f, Runner.DeltaTime) : 0.02f;
            return Mathf.Clamp(predicted, 0f, sim + lead);
        }


        private void HideAll()
        {
            if (_digit != null)
                _digit.Hide();

            if (_banner != null)
                _banner.Hide();
        }
    }
}
