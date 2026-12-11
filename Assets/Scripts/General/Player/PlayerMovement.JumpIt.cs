using System;
using System.Collections.Generic;
using Fusion;
using General.MiniGames.JumpIt;
using Network;
using UnityEngine;

namespace General.Player
{
    public partial class PlayerMovement
    {
        private const float JumpDuration = 1.25f;
        private const float JumpHeight = 1.65f;
        private const float FallDuration = 1.25f;
        private const float FallDistance = 3.4f;
        private const float HitDuration = 0.9f;

        [SerializeField] private float _jumpSafeHeight = 0.55f;

        private enum JumpItPose : byte
        {
            Grounded = 0,
            Jumping = 1,
            Falling = 2,
            Hit = 3,
        }

        private static readonly List<PlayerMovement> _all = new();

        public static IReadOnlyList<PlayerMovement> All => _all;
        public static event Action Eliminated;

        [Networked] private NetworkBool JumpPlaced { get; set; }
        [Networked] private NetworkBool JumpEliminated { get; set; }
        [Networked] private int JumpPlatform { get; set; }
        [Networked] private Vector2 JumpAnchor { get; set; }
        [Networked] private float JumpSpawnTime { get; set; }
        [Networked] private float JumpEliminatedTime { get; set; }
        [Networked] private float JumpMotionStart { get; set; }
        [Networked] private float JumpHitTime { get; set; }
        [Networked] private int JumpPoseValue { get; set; }

        private CircleCollider2D _bodyCollider;
        private SpriteRenderer _view;
        private Transform _viewTransform;
        private Vector3 _baseScale;
        private Color _baseColor;
        private int _baseSortingOrder;
        private float _bodyRadius = 0.5f;

        public bool JumpItWasPlaced => JumpPlaced;
        public bool JumpItIsEliminated => JumpEliminated;
        public bool JumpItIsGrounded => JumpPlaced && !JumpEliminated && CurrentPose == JumpItPose.Grounded;
        public int JumpItPlatformIndex => JumpPlatform;

        public override void Spawned()
        {
            if (!_all.Contains(this))
                _all.Add(this);

            _bodyCollider = GetComponent<CircleCollider2D>();
            if (_bodyCollider != null)
                _bodyRadius = _bodyCollider.radius;

            _view = GetComponentInChildren<SpriteRenderer>();
            if (_view != null)
            {
                _viewTransform = _view.transform;
                _baseScale = _viewTransform.localScale;
                _baseColor = _view.color;
                _baseSortingOrder = _view.sortingOrder;
            }
        }


        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _all.Remove(this);
            RestoreJumpVisual();
        }


        public void JumpItBind(int platformIndex)
        {
            if (!HasStateAuthority || JumpPlaced)
                return;

            Vector2 position = _rigidbody != null
                ? _rigidbody.position
                : (Vector2)transform.position;

            JumpPlatform = platformIndex;
            JumpAnchor = position;
            JumpSpawnTime = Runner.SimulationTime;
            JumpEliminatedTime = 0f;
            JumpMotionStart = 0f;
            JumpHitTime = 0f;
            JumpPoseValue = (int)JumpItPose.Grounded;
            JumpEliminated = false;
            JumpPlaced = true;

            if (_rigidbody != null)
            {
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
            }

            if (_bodyCollider != null)
                _bodyCollider.enabled = true;
        }


        public void JumpItEliminate()
        {
            if (!HasStateAuthority || !JumpPlaced || JumpEliminated || PlayerControlMode.MatchLocked)
                return;

            BeginElimination(JumpItPose.Hit);
        }


        public bool JumpItTryGetLowerHalf(out Bounds bounds)
        {
            bounds = default;

            if (!JumpPlaced || JumpEliminated)
                return false;

            if (_bodyCollider != null && !_bodyCollider.enabled)
                return false;

            Vector2 center = _rigidbody != null ? _rigidbody.position : (Vector2)transform.position;
            bounds = new Bounds(
                new Vector3(center.x, center.y - _bodyRadius * 0.5f, 0f),
                new Vector3(_bodyRadius * 2f, _bodyRadius, 1f));
            return true;
        }


        public int JumpItSurvivalMillis()
        {
            float end = JumpEliminated ? JumpEliminatedTime : Runner.SimulationTime;
            return Mathf.Max(0, Mathf.RoundToInt((end - JumpSpawnTime) * 1000f));
        }


        public void JumpItRestoreVisual()
        {
            if (_bodyCollider != null)
                _bodyCollider.enabled = true;

            RestoreJumpVisual();
        }


        public void JumpItReset()
        {
            JumpItRestoreVisual();

            if (Object == null || !Object.IsValid || !HasStateAuthority)
                return;

            JumpPlaced = false;
            JumpEliminated = false;
            JumpPoseValue = (int)JumpItPose.Grounded;
            JumpEliminatedTime = 0f;
            JumpMotionStart = 0f;
            JumpHitTime = 0f;
        }


        private void SimulateJumpIt()
        {
            if (!JumpPlaced)
                return;

            if (!HasStateAuthority && !HasInputAuthority)
                return;

            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;

            if (JumpEliminated)
            {
                if (CurrentPose == JumpItPose.Jumping)
                    TickJump();
                else
                    TickEliminationMotion();
                return;
            }

            if (PlayerControlMode.MatchLocked)
            {
                if (JumpEliminated && CurrentPose == JumpItPose.Jumping)
                    TickJump();
                else if (JumpEliminated && CurrentPose == JumpItPose.Falling)
                    TickEliminationMotion();
                else
                    FreezeJumpIt();

                return;
            }

            if (_bot != null)
            {
                if (_bot.ConsumeJump())
                    TryStartJump();
            }
            else if (GetInput(out NetworkInputData data) && data.jump)
                TryStartJump();

            if (CurrentPose == JumpItPose.Jumping)
                TickJump();
            else
                TickGrounded();
        }


        private void LateUpdate()
        {
            if (!PlayerControlMode.JumpOnly || _view == null || !JumpPlaced)
            {
                if (PlayerControlMode.JumpOnly && !JumpPlaced)
                    RestoreJumpVisual();

                return;
            }

            switch (CurrentPose)
            {
                case JumpItPose.Jumping:
                    ApplyJumpVisual();
                    if (JumpEliminated)
                        ApplyHitColor();
                    break;
                case JumpItPose.Falling:
                    ApplyFallVisual();
                    break;
                case JumpItPose.Hit:
                    ApplyHitVisual();
                    break;
                default:
                    RestoreJumpVisual();
                    break;
            }
        }


        private JumpItPose CurrentPose => (JumpItPose)JumpPoseValue;


        private void TryStartJump()
        {
            if (CurrentPose != JumpItPose.Grounded || JumpEliminated)
                return;

            JumpPoseValue = (int)JumpItPose.Jumping;
            JumpMotionStart = Runner.SimulationTime;
        }


        private void TickJump()
        {
            float t = MotionTime(JumpDuration);
            if (t >= 1f)
            {
                Land();
                return;
            }

            float height = 4f * JumpHeight * t * (1f - t);
            _rigidbody.position = JumpAnchor + Vector2.up * height;

            if (!JumpEliminated)
                ApplyJumpSafety();
        }


        private void Land()
        {
            if (JumpEliminated)
            {
                JumpPoseValue = (int)JumpItPose.Hit;
                PinToAnchor();
                return;
            }

            if (!PlayerControlMode.MatchLocked && !IsFloorSolid())
            {
                BeginElimination(JumpItPose.Falling);
                return;
            }

            JumpPoseValue = (int)JumpItPose.Grounded;
            PinToAnchor();
            ApplyJumpSafety();
        }


        private void TickGrounded()
        {
            PinToAnchor();
            ApplyJumpSafety();

            if (!IsFloorSolid())
                BeginElimination(JumpItPose.Falling);
        }


        private void BeginElimination(JumpItPose pose)
        {
            if (JumpEliminated)
                return;

            bool keepJump = pose == JumpItPose.Hit && CurrentPose == JumpItPose.Jumping;
            JumpEliminatedTime = Runner.SimulationTime;
            JumpHitTime = Runner.SimulationTime;
            JumpEliminated = true;

            if (!keepJump)
            {
                JumpPoseValue = (int)pose;
                JumpMotionStart = Runner.SimulationTime;
            }

            if (_bodyCollider != null)
                _bodyCollider.enabled = false;

            if (HasStateAuthority)
                Eliminated?.Invoke();
        }


        private void TickEliminationMotion()
        {
            if (CurrentPose == JumpItPose.Hit)
            {
                PinToAnchor();
                return;
            }

            float t = Mathf.Clamp01(MotionTime(FallDuration));
            float drop = FallDistance * t * t;
            _rigidbody.position = JumpAnchor + Vector2.down * drop;
        }


        private void PinToAnchor()
        {
            _rigidbody.position = JumpAnchor;
        }


        private void FreezeJumpIt()
        {
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
        }


        private void ApplyJumpSafety()
        {
            if (_bodyCollider == null || JumpEliminated)
                return;

            float rise = _rigidbody.position.y - JumpAnchor.y;
            _bodyCollider.enabled = rise < _jumpSafeHeight;
        }


        private bool IsFloorSolid()
        {
            PlatformDissolver floor = PlatformDissolver.Instance;
            if (floor == null)
                return true;

            return floor.IsSolid(JumpPlatform);
        }


        private float MotionTime(float duration)
        {
            if (duration <= 0f)
                return 1f;

            return (Runner.SimulationTime - JumpMotionStart) / duration;
        }


        private void ApplyJumpVisual()
        {
            float t = Mathf.Clamp01(MotionTime(JumpDuration));
            float apex = Mathf.Sin(t * Mathf.PI);
            Vector3 scale = new Vector3(1f - apex * 0.18f, 1f + apex * 0.22f, 1f);

            if (t < 0.14f)
            {
                float takeoff = t / 0.14f;
                scale = Vector3.Lerp(new Vector3(1.28f, 0.72f, 1f), scale, takeoff);
            }
            else if (t > 0.86f)
            {
                float landing = (t - 0.86f) / 0.14f;
                scale = Vector3.Lerp(scale, new Vector3(1.22f, 0.78f, 1f), landing);
            }

            _viewTransform.localScale = Vector3.Scale(_baseScale, scale);
            _viewTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * 8f);
            _view.color = _baseColor;
            _view.sortingOrder = _baseSortingOrder;
        }


        private void ApplyFallVisual()
        {
            float t = Mathf.Clamp01(MotionTime(FallDuration));
            float narrow = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01(t / 0.18f));
            Color color = _baseColor;
            color.a = t < 0.55f ? _baseColor.a : Mathf.Lerp(_baseColor.a, 0f, (t - 0.55f) / 0.45f);

            _viewTransform.localScale = Vector3.Scale(_baseScale, new Vector3(narrow, 1f, 1f));
            _viewTransform.localRotation = Quaternion.identity;
            _view.color = color;
            _view.sortingOrder = _baseSortingOrder - 1000;
        }


        private void ApplyHitVisual()
        {
            ApplyHitColor();
            _viewTransform.localScale = _baseScale;
            _viewTransform.localRotation = Quaternion.identity;
            _view.sortingOrder = _baseSortingOrder;
        }


        private void ApplyHitColor()
        {
            const float BlackenPortion = 0.35f;

            if (JumpHitTime <= 0f || HitDuration <= 0f)
                return;

            float t = Mathf.Clamp01((Runner.SimulationTime - JumpHitTime) / HitDuration);
            Color black = new Color(0f, 0f, 0f, _baseColor.a);

            if (t < BlackenPortion)
            {
                _view.color = Color.Lerp(_baseColor, black, t / BlackenPortion);
            }
            else
            {
                float fade = (t - BlackenPortion) / (1f - BlackenPortion);
                black.a = Mathf.Lerp(_baseColor.a, 0f, fade);
                _view.color = black;
            }
        }


        private void RestoreJumpVisual()
        {
            if (_viewTransform != null)
            {
                _viewTransform.localScale = _baseScale;
                _viewTransform.localRotation = Quaternion.identity;
            }

            if (_view != null)
            {
                _view.color = _baseColor;
                _view.sortingOrder = _baseSortingOrder;
            }
        }
    }
}
