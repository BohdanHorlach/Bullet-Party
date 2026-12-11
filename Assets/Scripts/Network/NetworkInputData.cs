using Fusion;
using UnityEngine;


namespace Network
{
    public struct NetworkInputData : INetworkInput
    {
        public Vector2 direction;
        public NetworkBool jump;
    }
}