using Fusion;


namespace General.Match
{
    public class Participant : NetworkBehaviour
    {
        public override void Spawned()
        {
            if (ParticipantRegistry.Instance != null)
                ParticipantRegistry.Instance.Register(Object);
        }


        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (ParticipantRegistry.Instance != null)
                ParticipantRegistry.Instance.Unregister(Object);
        }
    }
}
