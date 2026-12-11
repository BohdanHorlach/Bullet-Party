using Fusion;
using System;
using UnityEngine;


namespace General.Bullet
{
    public class BulletMediator : MonoBehaviour
    {
        [SerializeField] private BulletMovement _movement;
        [SerializeField] private BulletCollisionHandler _collisionHandler;

        private BulletSpawner _spawner;

        public static Action<NetworkId, NetworkId> OnHitTarget;

        private void OnEnable()
        {
            _collisionHandler.OnHit += ReleaseBullet;
        }


        private void OnDisable()
        {
            _collisionHandler.OnHit -= ReleaseBullet;
        }


        private void ReleaseBullet(NetworkId? targetId)
        {
            if(_spawner != null)
                _spawner.Release(_collisionHandler.Object);

            if (targetId.HasValue == false || _spawner == null || _spawner.Object == null)
                return;

            OnHitTarget?.Invoke(targetId.Value, _spawner.Object.Id);
        }


        public void Initialize(BulletSpawner spawner, Vector3 position, Vector3 direction)
        {
            _spawner = spawner;
            _movement.Initialize(position, direction);
            _collisionHandler.Inialize(spawner.Object.Id, spawner.BulletType);
        }
    }
}