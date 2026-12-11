using System.Collections.Generic;
using General.Bullet;
using General.MiniGames;
using General.Player;
using UnityEngine;

namespace General.Bots
{
    public static class BotSense
    {
        public const int BlockLayers = (1 << 0) | (1 << 7);

        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[12];
        private static readonly ContactFilter2D Blocks = CreateBlocks();


        public static bool HasClearShot(Vector2 from, Vector2 to, PlayerType type)
        {
            Vector2 delta = to - from;
            float distance = delta.magnitude;

            if (distance < 0.05f)
                return false;

            int count = Physics2D.Raycast(from, delta / distance, Blocks, Hits, distance);

            for (int i = 0; i < count; i++)
            {
                Collider2D collider = Hits[i].collider;

                if (collider == null || collider.isTrigger)
                    continue;

                ObstacleState obstacle = collider.GetComponentInParent<ObstacleState>();

                if (obstacle != null && obstacle.CanIgnored(type))
                    continue;

                if (collider.GetComponentInParent<PlayerMovement>() != null)
                    continue;

                return false;
            }

            return true;
        }


        public static Vector2 AvoidWalls(Vector2 position, Vector2 direction, float radius, float distance)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return Vector2.zero;

            Vector2 dir = direction.normalized;
            int count = Physics2D.CircleCast(position, radius, dir, Blocks, Hits, distance);
            RaycastHit2D hit = default;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                if (Hits[i].collider == null || Hits[i].collider.isTrigger)
                    continue;

                hit = Hits[i];
                found = true;
                break;
            }

            if (!found)
                return dir;

            Vector2 slide = Vector2.Perpendicular(hit.normal);

            if (Vector2.Dot(slide, dir) < 0f)
                slide = -slide;

            return slide.sqrMagnitude > 0.0001f ? slide.normalized : dir;
        }


        public static bool TryDodgeBullet(Vector2 position, float lookahead, out Vector2 away)
        {
            away = Vector2.zero;
            IReadOnlyList<BulletMovement> bullets = BulletMovement.Active;
            float best = float.MaxValue;
            bool found = false;

            for (int i = 0; i < bullets.Count; i++)
            {
                BulletMovement bullet = bullets[i];

                if (bullet == null || !bullet.isActiveAndEnabled)
                    continue;

                Vector2 direction = bullet.MoveDirection;

                if (direction.sqrMagnitude < 0.01f)
                    continue;

                direction.Normalize();
                Vector2 bulletPos = bullet.transform.position;
                float along = Vector2.Dot(position - bulletPos, direction);

                if (along <= 0.2f || along > lookahead || along >= best)
                    continue;

                Vector2 closest = bulletPos + direction * along;

                if ((position - closest).sqrMagnitude > 0.36f)
                    continue;

                Vector2 lateral = position - closest;

                if (lateral.sqrMagnitude < 0.0001f)
                    lateral = new Vector2(-direction.y, direction.x);

                away = lateral.normalized;
                best = along;
                found = true;
            }

            return found;
        }


        private static ContactFilter2D CreateBlocks()
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = false;
            filter.SetLayerMask(BlockLayers);
            return filter;
        }
    }
}
