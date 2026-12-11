using Fusion;
using General.Match;
using UnityEngine;


namespace General.Match.PlayerPlacement
{
    public class SpawnCoordinator : NetworkBehaviour
    {
        [SerializeField] private BaseSpawnPointAssigner _spawnPointAssigner;
        [SerializeField] protected Transform _trackingTarget = null;

        public static SpawnCoordinator Instance;
        public bool IsPlacementComplete { get; private set; }


        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(this);
        }


        public override void Spawned()
        {
            base.Spawned();
            AttachTracking();

            if (!Object.HasStateAuthority)
                return;

            PlaceParticipants();
            IsPlacementComplete = true;
        }


        private void PlaceParticipants()
        {
            if (_spawnPointAssigner == null || ParticipantRegistry.Instance == null)
                return;

            foreach (NetworkObject playerObject in ParticipantRegistry.Instance.Participants)
            {
                if (playerObject == null)
                    continue;

                _spawnPointAssigner.SetPlace(playerObject);
            }
        }


        private void AttachTracking()
        {
            foreach (var player in Runner.ActivePlayers)
            {
                if (player != null && player == Runner.LocalPlayer)
                {
                    NetworkObject localPlayer = Runner.GetPlayerObject(player);
                    _trackingTarget.SetParent(localPlayer.transform, false);
                }
            }
        }
    }
}
