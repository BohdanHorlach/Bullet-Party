using Fusion;
using General.Player;
using UnityEngine;


[System.Serializable]
public struct PlayerSpawnConfig
{
    [System.Serializable]
    public struct SpawnConfig
    {
        public NetworkPrefabRef Prefab;
        public Transform Position;
        public PlayerType PlayerType;
    }

    public SpawnConfig[] Configs;
}
