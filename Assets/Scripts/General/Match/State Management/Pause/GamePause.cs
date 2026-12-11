using Fusion;
using UnityEngine;


namespace General.Match.StateManagement
{
    /// <summary>Single entry point for global match pause (players, bullets, match timers).</summary>
    public static class GamePause
    {
        public static bool IsPaused =>
            GamePauseState.Instance != null && GamePauseState.Instance.IsGamePaused;

        public static void SetPaused(bool paused)
        {
            if (GamePauseState.Instance == null)
            {
                Debug.LogWarning("[GamePause] Add the Game Pause prefab to the active minigame scene.");
                return;
            }

            GamePauseState.Instance.RequestPaused(paused);
        }


        /// <summary>Keeps a tick timer from elapsing while the match is paused.</summary>
        public static TickTimer Hold(NetworkRunner runner, TickTimer timer)
        {
            if (!IsPaused || runner == null || !timer.IsRunning)
                return timer;

            float? remaining = timer.RemainingTime(runner);
            if (!remaining.HasValue)
                return timer;

            float delta = runner.DeltaTime;
            if (delta <= 0f)
                return timer;

            int ticks = Mathf.FloorToInt((remaining.Value + delta) / delta);
            if (ticks < 1)
                ticks = 1;

            return TickTimer.CreateFromSeconds(runner, ticks * delta);
        }
    }
}
