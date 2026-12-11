using Fusion;
using General.Match.StateManagement;
using System;
using TMPro;
using UnityEngine;


namespace General.MiniGames
{
    public class ActionTimer : NetworkBehaviour
    {
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private float _duration = 60f;
        [Networked] private TickTimer Timer { get; set; }

        public Action OnFinish;
        public bool IsRunning => Timer.IsRunning;

        private bool _finishNotified;
        private int _pausedSeconds = -1;

        public bool IsMatchRunning(NetworkRunner runner)
        {
            return Timer.IsRunning && !Timer.ExpiredOrNotRunning(runner);
        }


        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                Timer = TickTimer.CreateFromSeconds(
                    Runner,
                    _duration
                );
            }
        }


        public override void Render()
        {
            if (!Timer.IsRunning || _timerText == null)
                return;

            if (GamePause.IsPaused)
            {
                if (_pausedSeconds < 0)
                {
                    float frozen = Timer.RemainingTime(Runner) ?? _duration;
                    _pausedSeconds = Mathf.Max(0, Mathf.RoundToInt(frozen));
                    _timerText.text = _pausedSeconds.ToString();
                }

                return;
            }

            _pausedSeconds = -1;
            float remaining = Timer.RemainingTime(Runner) ?? 0f;
            _timerText.text = Mathf.CeilToInt(remaining).ToString();
        }


        public void ForceFinish()
        {
            if (!HasStateAuthority)
                return;

            NotifyFinished();
        }


        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            if (GamePause.IsPaused)
            {
                Timer = GamePause.Hold(Runner, Timer);
                return;
            }

            if (Timer.Expired(Runner))
                NotifyFinished();
        }


        private void NotifyFinished()
        {
            if (_finishNotified)
                return;

            _finishNotified = true;
            Timer = TickTimer.None;
            OnFinish?.Invoke();
        }
    }
}
