using Fusion;
using General.Match.StateManagement;
using General.Player;
using UnityEngine;

namespace General.MiniGames.JumpIt
{
    public class LaserTrap : JumpItTrapBase
    {
        [SerializeField] private LaserPoseTransition _laser;
        [SerializeField] private float _holdDuration = 1f;
        [SerializeField] private int _sequenceStartIndex;
        [SerializeField] private float _hitPadding = 0.2f;

        [Networked] private int SyncedStateIndex { get; set; }
        [Networked] private int SequenceStep { get; set; }
        [Networked] private TickTimer StepTimer { get; set; }

        private int _lastRenderedState = int.MinValue;


        protected override void OnActivated()
        {
            if (_laser == null || _laser.StateCount <= 0)
            {
                CompleteTrap();
                return;
            }

            ShowTrap();
            IsBusy = true;
            SequenceStep = Mathf.Clamp(_sequenceStartIndex, 0, _laser.StateCount - 1);
            BeginSequenceStep();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsBusy || PlayerControlMode.MatchLocked)
                return;

            if (GamePause.IsPaused)
            {
                StepTimer = GamePause.Hold(Runner, StepTimer);
                return;
            }

            if (StepTimer.Expired(Runner))
                BeginSequenceStep();

            if (IsBusy)
                DetectLowerHalfHits();
        }

        public override void Render()
        {
            base.Render();

            if (_laser == null)
                return;

            if (_lastRenderedState == SyncedStateIndex)
                return;

            _lastRenderedState = SyncedStateIndex;

            if (SyncedStateIndex == 0)
                _laser.ApplyState(0);
            else
                _laser.TransitionToState(SyncedStateIndex);
        }

        private void BeginSequenceStep()
        {
            int stateCount = _laser.StateCount;

            if (SequenceStep >= stateCount)
            {
                SyncedStateIndex = 0;
                CompleteTrap();
                return;
            }

            SyncedStateIndex = SequenceStep;
            SequenceStep++;

            float stepDuration = _laser.TransitionDuration + _holdDuration;
            StepTimer = TickTimer.CreateFromSeconds(Runner, stepDuration);
        }


        private void DetectLowerHalfHits()
        {
            if (_laser == null || !_laser.TryGetBeamBounds(out Bounds beam, _hitPadding))
                return;

            foreach (PlayerMovement player in PlayerMovement.All)
            {
                if (player == null || !player.JumpItTryGetLowerHalf(out Bounds body))
                    continue;

                if (Overlaps2D(beam, body))
                    player.JumpItEliminate();
            }
        }


        private static bool Overlaps2D(Bounds a, Bounds b)
        {
            return a.min.x <= b.max.x
                   && a.max.x >= b.min.x
                   && a.min.y <= b.max.y
                   && a.max.y >= b.min.y;
        }
    }
}