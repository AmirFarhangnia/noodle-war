using Fusion;
using UnityEngine;

namespace NoodleWar.Online
{
    public enum NoodleButton { Jump, Sprint, Shoot, Eat, Shield, Drop }

    public struct NoodleInput : INetworkInput
    {
        public Vector2 Move;
        public Vector2 Look;
        public NetworkButtons Buttons;
    }
}

