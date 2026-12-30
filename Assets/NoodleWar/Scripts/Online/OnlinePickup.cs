using Fusion;
using UnityEngine;

namespace NoodleWar.Online
{
    public sealed class OnlinePickup : NetworkBehaviour
    {
        [SerializeField] private GameObject packetVisual;
        public override void Spawned()
        {
            if(packetVisual) packetVisual.SetActive(false);
            foreach(var r in GetComponentsInChildren<Renderer>(true))r.enabled=false;
            foreach(var col in GetComponentsInChildren<Collider>(true))col.enabled=false;
        }
    }
}
