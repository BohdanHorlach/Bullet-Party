using Fusion;
using General.Match.StateManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace General.Player
{
    public class PlayerKnockback : NetworkBehaviour
    {
        private const float BodyRadius = 0.42f;

        [SerializeField] private Rigidbody2D _rigidbody;
        [SerializeField] private float _knockbackDuration = 0.25f;

        [Networked] private TickTimer KnockbackTimer { get; set; }

        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];
        private static readonly ContactFilter2D Walls = CreateWalls();

        private Vector2 _safePosition;
        private bool _hasSafePosition;

        public bool IsKnockback => !KnockbackTimer.ExpiredOrNotRunning(Runner);


        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _rigidbody == null)
                return;

            if (GamePause.IsPaused)
            {
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
                _safePosition = _rigidbody.position;
                _hasSafePosition = true;
                return;
            }

            if (KnockbackTimer.Expired(Runner))
            {
                KnockbackTimer = default;
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
            }

            if (!PlayerControlMode.JumpOnly)
                KeepInsideArena();
        }


        private void KeepInsideArena()
        {
            Vector2 position = _rigidbody.position;

            if (!_hasSafePosition)
            {
                _safePosition = position;
                _hasSafePosition = true;
                return;
            }

            Vector2 delta = position - _safePosition;
            float distance = delta.magnitude;

            if (distance < 0.001f)
                return;

            // A scene spawn jumps much farther than one tick of movement. Keep that spot.
            if (distance > 1.25f)
            {
                _safePosition = position;
                return;
            }

            Vector2 direction = delta / distance;
            int count = Physics2D.CircleCast(_safePosition, BodyRadius, direction, Walls, Hits, distance);
            RaycastHit2D block = default;
            bool blocked = false;
            float nearest = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider2D collider = Hits[i].collider;

                if (collider == null || collider.isTrigger || collider.attachedRigidbody == _rigidbody)
                    continue;

                if (collider.GetComponent<TilemapCollider2D>() == null
                    && collider.GetComponent<CompositeCollider2D>() == null)
                    continue;

                if (Hits[i].distance >= nearest)
                    continue;

                nearest = Hits[i].distance;
                block = Hits[i];
                blocked = true;
            }

            if (!blocked)
            {
                _safePosition = position;
                return;
            }

            float allowed = Mathf.Max(0f, block.distance - 0.02f);
            Vector2 stopped = _safePosition + direction * allowed;
            _rigidbody.position = stopped;
            _safePosition = stopped;

            Vector2 velocity = _rigidbody.linearVelocity;
            float intoWall = Vector2.Dot(velocity, -block.normal);

            if (intoWall > 0f)
                _rigidbody.linearVelocity = velocity + block.normal * intoWall;
        }


        private static ContactFilter2D CreateWalls()
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = false;
            filter.SetLayerMask(1 << 0);
            return filter;
        }


        public void ApplyKnockback(Vector2 direction, float force)
        {
            if (PlayerControlMode.JumpOnly)
                return;

            if (!HasStateAuthority || _rigidbody == null)
                return;

            KnockbackTimer = TickTimer.CreateFromSeconds(Runner, _knockbackDuration);
            _rigidbody.linearVelocity = direction.normalized * force;
            _rigidbody.angularVelocity = 0f;
        }


        public void Stop()
        {
            if (!HasStateAuthority || _rigidbody == null)
                return;

            KnockbackTimer = default;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
        }


        public void AcceptTeleport()
        {
            Stop();
            _hasSafePosition = false;
        }
    }
}