using General.MiniGames.JumpIt;
using General.Player;
using UnityEngine;

namespace General.Bots
{
    public class BotJumpIt
    {
        private bool _armed;
        private bool _urgent;
        private float _wait;


        public void Reset()
        {
            _armed = false;
            _urgent = false;
            _wait = 0f;
        }


        public void Tick(BotContext ctx)
        {
            ctx.DesiredVelocity = Vector2.zero;

            if (ctx.Movement == null
                || !ctx.Movement.JumpItWasPlaced
                || ctx.Movement.JumpItIsEliminated
                || PlayerControlMode.MatchLocked)
            {
                Reset();
                return;
            }

            bool platform = PlatformThreat(ctx.Movement.JumpItPlatformIndex);
            bool urgent = LaserThreat(ctx) || BulletThreat(ctx);

            if (!platform && !urgent)
            {
                Reset();
                return;
            }

            if (!ctx.Movement.JumpItIsGrounded)
                return;

            Arm(ctx.Profile.Skill, urgent);

            _wait -= ctx.DeltaTime;

            if (_wait > 0f)
                return;

            ctx.Jump = true;
            Reset();
        }


        private void Arm(BotSkill skill, bool urgent)
        {
            if (_armed && _urgent == urgent)
                return;

            float next = Random.value < skill.JumpMistake
                ? 99f
                : urgent
                    ? Random.Range(skill.JumpDelayMin, skill.JumpDelayMax)
                    : Random.Range(skill.PlatformDelayMin, skill.PlatformDelayMax);

            if (!_armed || (urgent && !_urgent))
                _wait = next;

            _armed = true;
            _urgent = urgent;
        }


        private static bool PlatformThreat(int platformIndex)
        {
            PlatformDissolver floor = PlatformDissolver.Instance;
            return floor != null && floor.IsWarningOn(platformIndex);
        }


        private static bool LaserThreat(BotContext ctx)
        {
            return ctx.LaserSense != null && ctx.LaserSense.IsHaveObjectInSpace;
        }


        private static bool BulletThreat(BotContext ctx)
        {
            return BotSense.TryDodgeBullet(ctx.Position, ctx.Profile.Skill.BulletLookahead, out _);
        }
    }
}
