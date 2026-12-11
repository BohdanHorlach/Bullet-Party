using System.Collections.Generic;
using Fusion;
using Fusion.Addons.Physics;
using General.Match;
using General.MiniGames;
using General.Player;
using General.Utils;
using UnityEngine;


namespace General.Match.Final
{
    public class FinalStandPlacement : NetworkBehaviour
    {
        private static readonly string[] StandNames =
        {
            "First",
            "Second",
            "Third",
            "Fourth"
        };

        private bool _placed;


        public override void Spawned()
        {
            InputReader.IsInputLocked = true;
        }


        private void OnDisable()
        {
            InputReader.IsInputLocked = false;
        }


        private void Update()
        {
            InputReader.IsInputLocked = true;
        }


        public override void FixedUpdateNetwork()
        {
            if (_placed || !HasStateAuthority)
                return;

            _placed = PlacePlayers();
        }


        private bool PlacePlayers()
        {
            if (Runner == null || MatchRanking.Instance == null || ParticipantRegistry.Instance == null)
                return false;

            Transform[] stands = CollectStands();

            if (stands.Length == 0)
                return false;

            var players = new List<PlayerAvatar>();

            foreach (NetworkObject obj in ParticipantRegistry.Instance.Participants)
            {
                if (obj == null)
                    return false;

                if (!obj.TryGetComponent(out PlayerAvatar avatar))
                    continue;

                if (avatar.PlayerType == PlayerType.Other)
                    continue;

                players.Add(avatar);
            }

            if (players.Count == 0)
                return false;

            players.Sort(ComparePlayers);

            int count = Mathf.Min(players.Count, stands.Length);

            for (int i = 0; i < count; i++)
                Place(players[i], stands[i]);

            return true;
        }


        private static int ComparePlayers(PlayerAvatar a, PlayerAvatar b)
        {
            MatchRanking ranking = MatchRanking.Instance;

            int byTotal = ranking.GetScore(b.PlayerType).CompareTo(ranking.GetScore(a.PlayerType));

            if (byTotal != 0)
                return byTotal;

            int byLastRound = ranking.GetLastRoundScore(b.PlayerType)
                .CompareTo(ranking.GetLastRoundScore(a.PlayerType));

            if (byLastRound != 0)
                return byLastRound;

            return a.PlayerType.CompareTo(b.PlayerType);
        }


        private Transform[] CollectStands()
        {
            var stands = new List<Transform>(StandNames.Length);

            for (int i = 0; i < StandNames.Length; i++)
            {
                Transform stand = transform.Find(StandNames[i]);

                if (stand != null)
                    stands.Add(stand);
            }

            return stands.ToArray();
        }


        private static void Place(PlayerAvatar avatar, Transform stand)
        {
            Vector3 position = stand.position;
            position.z = 0f;

            if (avatar.TryGetComponent(out NetworkRigidbody2D body))
                body.Teleport(position, Quaternion.identity);

            if (avatar.TryGetComponent(out Rigidbody2D rigidbody))
            {
                rigidbody.linearVelocity = Vector2.zero;
                rigidbody.angularVelocity = 0f;
            }

            if (avatar.TryGetComponent(out PlayerKnockback knockback))
                knockback.Stop();
        }
    }
}
