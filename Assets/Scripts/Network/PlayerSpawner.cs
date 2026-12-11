using Fusion;
using Fusion.Addons.Physics;
using General.Bots;
using General.Bullet;
using General.Player;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace Network
{
    public class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private PlayerSpawnConfig _spawnConfig;
        [SerializeField] private NetworkPrefabRef _botPrefab;

        private static readonly PlayerType[] Colors =
        {
            PlayerType.Red,
            PlayerType.Yellow,
            PlayerType.Blue,
            PlayerType.Green
        };

        private readonly List<PlayerRef> _joinOrder = new();
        private readonly List<NetworkObject> _bots = new();
        private readonly Dictionary<PlayerType, BotLoadout> _botLoadout = new();
        private readonly Dictionary<NetworkObject, int> _lobbyPlaceCount = new();
        private int _campers;
        private int _rushers;
        private Dictionary<PlayerRef, NetworkObject> _spawned = new Dictionary<PlayerRef, NetworkObject>();

        public static Action<Transform> OnPlayerSpawn;
        public static PlayerSpawner Instance;


        private void Awake()
        {
            if(Instance == null)
                Instance = this;
        }


        private (NetworkPrefabRef, Transform) GetPrefabData(PlayerRef player)
        {
            _joinOrder.Add(player);
            int index = _joinOrder.Count - 1;

            if (index >= _spawnConfig.Configs.Length)
                throw new Exception("Too many players connected");

            NetworkPrefabRef prefab = _spawnConfig.Configs[index].Prefab;
            Transform spawnPoint = _spawnConfig.Configs[index].Position;

            return (prefab, spawnPoint);
        }


        public NetworkObject Spawn(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer)
                return null;

            (NetworkPrefabRef prefab, Transform spawnPoint) = GetPrefabData(player);

            NetworkObject networkPlayerObject = runner.Spawn(
                prefab, 
                Vector3.zero, 
                Quaternion.identity, 
                player,
                (runner, player) => { 
                    player.transform.SetParent(this.transform);
                    player.transform.position = spawnPoint.position;
                }
            );
            _spawned.Add(player, networkPlayerObject);
            runner.SetPlayerObject(player, networkPlayerObject);

            return networkPlayerObject;
        }


        public void EnsureBots(NetworkRunner runner)
        {
            if (runner == null || !runner.IsServer)
                return;

            _bots.RemoveAll(bot => bot == null);

            if (_bots.Count > 0)
                return;

            var present = new HashSet<PlayerType>();

            foreach (NetworkObject player in _spawned.Values)
            {
                if (player != null && player.TryGetComponent(out PlayerAvatar avatar))
                    present.Add(avatar.PlayerType);
            }

            int total = present.Count;

            for (int i = 0; i < Colors.Length && total < Colors.Length; i++)
            {
                if (present.Contains(Colors[i]))
                    continue;

                SpawnBot(runner, Colors[i]);
                total++;
            }
        }


        public void BeginLobbyPlacement()
        {
            _lobbyPlaceCount.Clear();
        }


        public bool TryPlaceAll()
        {
            bool done = true;

            foreach (NetworkObject player in _spawned.Values)
            {
                if (!TryPlace(player))
                    done = false;
            }

            for (int i = _bots.Count - 1; i >= 0; i--)
            {
                NetworkObject bot = _bots[i];

                if (bot == null)
                {
                    _bots.RemoveAt(i);
                    continue;
                }

                if (!TryPlace(bot))
                    done = false;
            }

            return done;
        }


        private bool TryPlace(NetworkObject obj)
        {
            if (obj == null || !obj.IsValid)
                return true;

            if (!obj.TryGetComponent(out PlayerAvatar avatar))
                return true;

            if (!TryGetSpawnPosition(avatar.PlayerType, out Vector3 position))
                return true;

            if (!obj.TryGetComponent(out NetworkRigidbody2D body))
                return true;

            _lobbyPlaceCount.TryGetValue(obj, out int count);

            if (count >= 2)
                return true;

            if (body.Object == null || !body.Object.IsInSimulation)
                return false;

            body.Teleport(position, Quaternion.identity);

            if (obj.TryGetComponent(out Rigidbody2D rigidbody))
            {
                rigidbody.position = position;
                rigidbody.linearVelocity = Vector2.zero;
                rigidbody.angularVelocity = 0f;
            }

            if (obj.TryGetComponent(out PlayerKnockback knockback))
                knockback.AcceptTeleport();

            if (obj.TryGetComponent(out PlayerMovement movement))
                movement.JumpItReset();

            count++;
            _lobbyPlaceCount[obj] = count;
            return count >= 2;
        }


        private bool TryGetSpawnPosition(PlayerType type, out Vector3 position)
        {
            position = default;

            if (_spawnConfig.Configs == null)
                return false;

            for (int i = 0; i < _spawnConfig.Configs.Length; i++)
            {
                PlayerSpawnConfig.SpawnConfig config = _spawnConfig.Configs[i];

                if (config.PlayerType != type || config.Position == null)
                    continue;

                position = config.Position.position;
                return true;
            }

            return false;
        }


        private void SpawnBot(NetworkRunner runner, PlayerType type)
        {
            Vector3 position = Vector3.zero;
            TryGetSpawnPosition(type, out position);

            NetworkObject bot = runner.Spawn(
                _botPrefab,
                position,
                Quaternion.identity,
                PlayerRef.None,
                (_, obj) =>
                {
                    if (obj.TryGetComponent(out PlayerAvatar avatar))
                        avatar.PlayerType = type;

                    BulletSpawner spawner = obj.GetComponentInChildren<BulletSpawner>();

                    if (spawner != null)
                        spawner.SetBulletType(type);

                    if (obj.TryGetComponent(out BotAppearance appearance))
                        appearance.Apply(type);

                    if (obj.TryGetComponent(out BotProfile profile))
                    {
                        BotLoadout loadout = LoadoutFor(type);
                        profile.Assign(loadout.Difficulty, loadout.HoldsZone);
                    }

                    obj.transform.SetParent(transform);
                    obj.transform.position = position;
                });

            if (bot != null)
                _bots.Add(bot);
        }


        private BotLoadout LoadoutFor(PlayerType type)
        {
            if (_botLoadout.TryGetValue(type, out BotLoadout loadout))
                return loadout;

            loadout.Difficulty = (BotDifficulty)UnityEngine.Random.Range(0, 3);
            loadout.HoldsZone = NextHoldsZone();
            _botLoadout[type] = loadout;
            return loadout;
        }


        private bool NextHoldsZone()
        {
            bool holds;

            if (_campers == 0 && _rushers > 0)
                holds = true;
            else if (_rushers == 0 && _campers > 0)
                holds = false;
            else
                holds = UnityEngine.Random.value < 0.5f;

            if (holds)
                _campers++;
            else
                _rushers++;

            return holds;
        }


        private struct BotLoadout
        {
            public BotDifficulty Difficulty;
            public bool HoldsZone;
        }


        public void Despawn(NetworkRunner runner, PlayerRef player)
        {
            if (!runner.IsServer)
                return;

            _joinOrder.Remove(player);

            if (!_spawned.TryGetValue(player, out NetworkObject networkObject))
                return;

            runner.Despawn(networkObject);
            _spawned.Remove(player);
        }
    }
}