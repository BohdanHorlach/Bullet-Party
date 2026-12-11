namespace General.Player
{
    /// <summary>
    /// Scene-wide control switch. Jump It turns movement and shooting off
    /// and keeps the match from accepting new jumps after the result is in.
    /// </summary>
    public static class PlayerControlMode
    {
        public static bool JumpOnly { get; private set; }
        public static bool MatchLocked { get; private set; }
        public static bool ShootingEnabled { get; private set; } = true;


        public static void SetJumpOnly(bool enabled)
        {
            JumpOnly = enabled;

            if (!enabled)
                MatchLocked = false;
        }


        public static void SetMatchLocked(bool locked)
        {
            MatchLocked = locked;
        }


        public static void SetShootingEnabled(bool enabled)
        {
            ShootingEnabled = enabled;
        }
    }
}
