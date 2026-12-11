using Fusion;
using General.Match.StateManagement;
using Network;
using UnityEngine;


namespace General.Match.Levels
{
    public class LevelSelector : NetworkBehaviour
    {
        [SerializeField] private int[] _levelIndexes;

        private int _placeAttempts;
        private bool _placed;


        public override void Spawned()
        {
            if (!Runner.IsServer)
            {
                gameObject.SetActive(false);
                return;
            }

            ReadyManager.Instance.OnAllPlayersReady += LoadRandomLevel;

            if (PlayerSpawner.Instance != null)
                PlayerSpawner.Instance.BeginLobbyPlacement();
        }


        public override void FixedUpdateNetwork()
        {
            if (!Runner.IsServer || _placed || _placeAttempts >= 180)
                return;

            _placeAttempts++;

            if (PlayerSpawner.Instance == null)
                return;

            _placed = PlayerSpawner.Instance.TryPlaceAll();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (ReadyManager.Instance != null)
                ReadyManager.Instance.OnAllPlayersReady -= LoadRandomLevel;
        }


        public async void LoadRandomLevel()
        {
            int randomLevelIndex = Random.Range(0, _levelIndexes.Length);
            int levelIndex = _levelIndexes[randomLevelIndex];
            Debug.Log($"load level with {levelIndex} index");

            if (PlayerSpawner.Instance != null)
                PlayerSpawner.Instance.EnsureBots(Runner);

            await NetworkBootstrap.Instance.SetNextScene(levelIndex);
        }
    }
}