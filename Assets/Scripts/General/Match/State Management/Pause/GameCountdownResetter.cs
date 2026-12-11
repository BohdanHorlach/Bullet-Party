using Fusion;


namespace General.Match.StateManagement
{
    /// <summary>Minigames start paused. <see cref="UI.MiniGames.MatchIntro"/> releases the pause after GO!.</summary>
    public class GameCountdownResetter : NetworkBehaviour
    {
        public override void Spawned()
        {
            base.Spawned();

            if (HasStateAuthority)
                GamePause.SetPaused(true);
        }
    }
}
