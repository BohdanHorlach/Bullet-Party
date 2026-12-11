using Fusion;
using General.Match;
using General.Player;
using UnityEngine;

namespace General.Bots
{
    public class BotHitHim
    {
        private float _fireTime;
        private float _strafeTime;
        private float _strafeSign = 1f;
        private float _dodgeTime;
        private float _wanderTime;
        private bool _dodging;
        private bool _hasHome;
        private bool _hasSample;
        private Vector2 _dodgeDir;
        private Vector2 _wander;
        private Vector2 _home;
        private Vector2 _sample;

        private const float ZoneRadius = 3.4f;


        public void Reset()
        {
            _fireTime = 0f;
            _strafeTime = 0f;
            _dodgeTime = 0f;
            _wanderTime = 0f;
            _dodging = false;
            _hasHome = false;
            _wander = Vector2.zero;
        }


        public void Tick(BotContext ctx)
        {
            BotSkill skill = ctx.Profile.Skill;
            float speed = ctx.Speed * skill.MoveScale;
            Vector2 position = ctx.Position;
            EnsureHome(position);

            if (ctx.Profile.HoldsZone)
            {
                TickCamp(ctx, position, speed, skill);
                return;
            }

            if (BotSense.TryDodgeBullet(position, skill.BulletLookahead, out Vector2 away) && _dodgeTime <= 0f)
            {
                _dodging = Random.value < skill.DodgeChance;
                _dodgeTime = 0.28f;
                _dodgeDir = away;
            }

            if (_dodgeTime > 0f)
                _dodgeTime -= ctx.DeltaTime;

            if (_dodging && _dodgeTime > 0f)
            {
                ctx.DesiredVelocity = BotSense.AvoidWalls(position, _dodgeDir, 0.32f, 0.8f) * speed;
                TryShoot(ctx, position);
                return;
            }

            _dodging = false;

            if (!TryFindTarget(ctx, out Transform target, false))
            {
                Wander(ctx, position, speed);
                return;
            }

            Vector2 toTarget = (Vector2)target.position - position;

            if (toTarget.sqrMagnitude < 0.04f)
            {
                ctx.DesiredVelocity = Vector2.zero;
                TryShoot(ctx, position, target);
                return;
            }

            _strafeTime -= ctx.DeltaTime;

            if (_strafeTime <= 0f)
            {
                _strafeSign = Random.value < 0.5f ? -1f : 1f;
                _strafeTime = Random.Range(0.8f, 1.6f);
            }

            Vector2 forward = toTarget.normalized;
            Vector2 side = new Vector2(-forward.y, forward.x) * _strafeSign;
            Vector2 desired = (forward + side * skill.Strafe).normalized;
            ctx.DesiredVelocity = BotSense.AvoidWalls(position, desired, 0.32f, 0.8f) * speed;
            TryShoot(ctx, position, target);
        }


        private void TickCamp(BotContext ctx, Vector2 position, float speed, BotSkill skill)
        {
            Vector2 fromHome = position - _home;
            bool outside = fromHome.sqrMagnitude > ZoneRadius * ZoneRadius;

            if (BotSense.TryDodgeBullet(position, skill.BulletLookahead, out Vector2 away) && _dodgeTime <= 0f)
            {
                _dodging = Random.value < skill.DodgeChance;
                _dodgeTime = 0.28f;
                _dodgeDir = away;
            }

            if (_dodgeTime > 0f)
                _dodgeTime -= ctx.DeltaTime;

            if (_dodging && _dodgeTime > 0f && !outside)
            {
                ctx.DesiredVelocity = StayInZone(position, _dodgeDir, speed);
                TryShoot(ctx, position, null, true);
                return;
            }

            _dodging = false;

            if (outside)
            {
                ctx.DesiredVelocity = BotSense.AvoidWalls(position, -fromHome, 0.32f, 0.8f) * speed;
                TryShoot(ctx, position, null, true);
                return;
            }

            _wanderTime -= ctx.DeltaTime;

            if (_wanderTime <= 0f || _wander.sqrMagnitude < 0.01f)
            {
                _wander = Random.insideUnitCircle.normalized;
                _wanderTime = Random.Range(0.8f, 1.8f);
            }

            Vector2 next = position + _wander * 0.4f;

            if ((next - _home).sqrMagnitude > ZoneRadius * ZoneRadius)
                _wander = (_home - position).normalized;

            ctx.DesiredVelocity = BotSense.AvoidWalls(position, _wander, 0.32f, 0.8f) * speed * 0.45f;
            TryShoot(ctx, position, null, true);
        }


        private Vector2 StayInZone(Vector2 position, Vector2 direction, float speed)
        {
            Vector2 move = BotSense.AvoidWalls(position, direction, 0.32f, 0.8f);
            Vector2 next = position + move * 0.35f;

            if ((next - _home).sqrMagnitude > ZoneRadius * ZoneRadius)
                move = (_home - position).normalized;

            return move * speed;
        }


        private void EnsureHome(Vector2 position)
        {
            bool teleported = _hasSample && (position - _sample).sqrMagnitude > 4f;
            _sample = position;
            _hasSample = true;

            if (_hasHome && !teleported)
                return;

            _home = position;
            _hasHome = true;
        }


        private void Wander(BotContext ctx, Vector2 position, float speed)
        {
            _wanderTime -= ctx.DeltaTime;

            if (_wanderTime <= 0f || _wander.sqrMagnitude < 0.01f)
            {
                _wander = Random.insideUnitCircle.normalized;
                _wanderTime = Random.Range(0.6f, 1.4f);
            }

            ctx.DesiredVelocity = BotSense.AvoidWalls(position, _wander, 0.32f, 0.8f) * speed;
        }


        private void TryShoot(BotContext ctx, Vector2 position, Transform target = null, bool zoneOnly = false)
        {
            if (target == null && !TryFindTarget(ctx, out target, zoneOnly))
                return;

            _fireTime -= ctx.DeltaTime;

            if (_fireTime > 0f || ctx.Gun == null || ctx.Avatar == null)
                return;

            if (!PlayerControlMode.ShootingEnabled || PlayerControlMode.JumpOnly)
                return;

            Vector2 aim = (Vector2)target.position - position;

            if (aim.sqrMagnitude < 0.04f)
                return;

            if (!BotSense.HasClearShot(position, target.position, ctx.Avatar.PlayerType))
                return;

            aim = (aim.normalized + Random.insideUnitCircle * ctx.Profile.Skill.AimSpread).normalized;
            ctx.Gun.Fire(aim);
            _fireTime = ctx.Profile.Skill.FireInterval;
        }


        private bool TryFindTarget(BotContext ctx, out Transform target, bool zoneOnly)
        {
            target = null;

            if (ParticipantRegistry.Instance == null || ctx.Self == null)
                return false;

            float best = float.MaxValue;
            float zoneLimit = ZoneRadius * ZoneRadius;

            foreach (NetworkObject player in ParticipantRegistry.Instance.Participants)
            {
                if (player == null || player == ctx.Self)
                    continue;

                Vector2 point = player.transform.position;

                if (zoneOnly && (point - _home).sqrMagnitude > zoneLimit)
                    continue;

                float distance = (point - ctx.Position).sqrMagnitude;

                if (distance >= best)
                    continue;

                best = distance;
                target = player.transform;
            }

            return target != null;
        }
    }
}
