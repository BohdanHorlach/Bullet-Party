using Fusion;
using General.Bullet;
using General.MiniGames.DeathMatch;
using General.MiniGames.Maze;
using General.Player;
using Searching;
using UnityEngine;

namespace General.Bots
{
    public class BotBrain : MonoBehaviour
    {
        private enum Mode
        {
            None,
            HitHim,
            Maze,
            JumpIt
        }

        public Vector2 DesiredVelocity { get; private set; }

        private readonly BotContext _context = new();
        private readonly BotHitHim _hitHim = new();
        private readonly BotMaze _maze = new();
        private readonly BotJumpIt _jumpIt = new();

        private BotProfile _profile;
        private Mode _mode;
        private bool _jump;
        private bool _stunned;


        private void Awake()
        {
            _profile = GetComponent<BotProfile>();
            _context.Transform = transform;
            _context.Movement = GetComponent<PlayerMovement>();
            _context.Avatar = GetComponent<PlayerAvatar>();
            _context.Gun = GetComponentInChildren<BulletSpawner>();
            _context.LaserSense = GetComponentInChildren<ObjectFinderByMask>();
            _context.Profile = _profile;
        }


        public void SetStunned(bool stunned)
        {
            _stunned = stunned;

            if (!stunned)
                return;

            DesiredVelocity = Vector2.zero;
            _jump = false;
        }


        public bool ConsumeJump()
        {
            bool jump = _jump;
            _jump = false;
            return jump;
        }


        public void Tick(float deltaTime, float speed, NetworkObject self)
        {
            DesiredVelocity = Vector2.zero;
            _jump = false;

            if (_stunned || _profile == null || !_profile.Assigned)
                return;

            _context.Profile = _profile;
            _context.Self = self;
            _context.DeltaTime = deltaTime;
            _context.Speed = speed;
            _context.DesiredVelocity = Vector2.zero;
            _context.Jump = false;

            Mode mode = ResolveMode();

            if (mode != _mode)
            {
                _mode = mode;
                _hitHim.Reset();
                _maze.Reset();
                _jumpIt.Reset();
            }

            switch (mode)
            {
                case Mode.HitHim:
                    _hitHim.Tick(_context);
                    break;
                case Mode.Maze:
                    _maze.Tick(_context);
                    break;
                case Mode.JumpIt:
                    _jumpIt.Tick(_context);
                    break;
            }

            DesiredVelocity = _context.DesiredVelocity;
            _jump = _context.Jump;
        }


        private static Mode ResolveMode()
        {
            if (PlayerControlMode.JumpOnly)
                return Mode.JumpIt;

            if (MazeMediator.Instance != null)
                return Mode.Maze;

            if (DissolvingObstacle.AnyAlive)
                return Mode.HitHim;

            return Mode.None;
        }
    }
}
