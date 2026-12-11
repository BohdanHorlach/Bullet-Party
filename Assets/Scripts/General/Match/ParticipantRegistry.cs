using System.Collections.Generic;
using Fusion;
using UnityEngine;


namespace General.Match
{
    public class ParticipantRegistry : MonoBehaviour
    {
        private readonly List<NetworkObject> _participants = new();

        public static ParticipantRegistry Instance { get; private set; }

        public IReadOnlyList<NetworkObject> Participants
        {
            get
            {
                _participants.RemoveAll(participant => participant == null);
                return _participants;
            }
        }


        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }


        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }


        public void Register(NetworkObject participant)
        {
            if (participant == null || _participants.Contains(participant))
                return;

            _participants.Add(participant);
        }


        public void Unregister(NetworkObject participant)
        {
            _participants.Remove(participant);
        }
    }
}
