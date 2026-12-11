using Fusion;
using General.Bots;
using General.Match.StateManagement;
using Network;
using UnityEngine;


namespace General.Player
{
    public partial class PlayerMovement : NetworkBehaviour
    {
        [SerializeField] private PlayerKnockback _knockback;
        [SerializeField] private Rigidbody2D _rigidbody;
        [SerializeField] private float _speed = 15f;

        private BotBrain _bot;


        private void Awake()
        {
            _bot = GetComponent<BotBrain>();
        }


        public override void FixedUpdateNetwork()
        {
            if (_bot != null)
            {
                TickBot();
                return;
            }

            if (PlayerControlMode.JumpOnly)
            {
                if (GamePause.IsPaused)
                {
                    if (HasStateAuthority || HasInputAuthority)
                        _rigidbody.linearVelocity = Vector2.zero;
                    return;
                }

                SimulateJumpIt();
                return;
            }

            if (GamePause.IsPaused)
            {
                if (HasStateAuthority)
                    _rigidbody.linearVelocity = Vector2.zero;
                return;
            }

            if (_knockback.IsKnockback)
                return;

            if (GetInput(out NetworkInputData data))
                _rigidbody.linearVelocity = data.direction.normalized * _speed;
        }


        private void TickBot()
        {
            if (!HasStateAuthority)
                return;

            if (GamePause.IsPaused)
            {
                _rigidbody.linearVelocity = Vector2.zero;
                return;
            }

            if (PlayerControlMode.JumpOnly)
            {
                _bot.Tick(Runner.DeltaTime, _speed, Object);
                SimulateJumpIt();
                return;
            }

            if (_knockback != null && _knockback.IsKnockback)
                return;

            _bot.Tick(Runner.DeltaTime, _speed, Object);
            _rigidbody.linearVelocity = _bot.DesiredVelocity;
        }
    }
}