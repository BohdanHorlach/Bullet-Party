namespace General.Bots
{
    public enum BotDifficulty
    {
        Easy,
        Normal,
        Hard
    }


    public struct BotSkill
    {
        public float MoveScale;
        public float AimSpread;
        public float FireInterval;
        public float DodgeChance;
        public float BulletLookahead;
        public float Strafe;
        public float RepathInterval;
        public float WanderChance;
        public float JumpDelayMin;
        public float JumpDelayMax;
        public float PlatformDelayMin;
        public float PlatformDelayMax;
        public float JumpMistake;
        public bool HoldFinish;


        public static BotSkill For(BotDifficulty difficulty)
        {
            switch (difficulty)
            {
                case BotDifficulty.Hard:
                    return new BotSkill
                    {
                        MoveScale = 1f,
                        AimSpread = 0.05f,
                        FireInterval = 0.2f,
                        DodgeChance = 0.92f,
                        BulletLookahead = 9f,
                        Strafe = 0.3f,
                        RepathInterval = 0.35f,
                        WanderChance = 0f,
                        JumpDelayMin = 0f,
                        JumpDelayMax = 0.03f,
                        PlatformDelayMin = 0.55f,
                        PlatformDelayMax = 0.66f,
                        JumpMistake = 0f,
                        HoldFinish = true
                    };

                case BotDifficulty.Normal:
                    return new BotSkill
                    {
                        MoveScale = 0.84f,
                        AimSpread = 0.22f,
                        FireInterval = 0.32f,
                        DodgeChance = 0.55f,
                        BulletLookahead = 5.5f,
                        Strafe = 0.55f,
                        RepathInterval = 0.75f,
                        WanderChance = 0.08f,
                        JumpDelayMin = 0.02f,
                        JumpDelayMax = 0.06f,
                        PlatformDelayMin = 0.5f,
                        PlatformDelayMax = 0.72f,
                        JumpMistake = 0.12f,
                        HoldFinish = true
                    };

                default:
                    return new BotSkill
                    {
                        MoveScale = 0.64f,
                        AimSpread = 0.55f,
                        FireInterval = 0.6f,
                        DodgeChance = 0.18f,
                        BulletLookahead = 1.6f,
                        Strafe = 1f,
                        RepathInterval = 1.5f,
                        WanderChance = 0.45f,
                        JumpDelayMin = 0.05f,
                        JumpDelayMax = 0.16f,
                        PlatformDelayMin = 0.42f,
                        PlatformDelayMax = 0.78f,
                        JumpMistake = 0.4f,
                        HoldFinish = false
                    };
            }
        }
    }
}
