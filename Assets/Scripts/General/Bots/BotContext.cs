using Fusion;
using General.Bullet;
using General.Player;
using Searching;
using UnityEngine;

namespace General.Bots
{
    public class BotContext
    {
        public BotProfile Profile;
        public Transform Transform;
        public PlayerMovement Movement;
        public PlayerAvatar Avatar;
        public BulletSpawner Gun;
        public ObjectFinderByMask LaserSense;
        public NetworkObject Self;
        public float DeltaTime;
        public float Speed;
        public Vector2 DesiredVelocity;
        public bool Jump;

        public Vector2 Position => Transform != null ? (Vector2)Transform.position : Vector2.zero;
    }
}
