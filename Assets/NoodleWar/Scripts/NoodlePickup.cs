using UnityEngine;

namespace NoodleWar
{
    [RequireComponent(typeof(Collider), typeof(Rigidbody))]
    public sealed class NoodlePickup : MonoBehaviour
    {
        [SerializeField] private GameObject packetVisual;
        [SerializeField] private NoodleFlavor flavor;
        [SerializeField, Min(0.1f)] private float respawnDelay = 5f;
        private Collider trigger;
        private float respawnAt;
        private Vector3[] spawnSites;
        public void SetSpawnSites(Vector3[] value) => spawnSites = value;
        public bool IsAvailable => respawnAt == 0f;
        public NoodleFlavor Flavor => flavor;
        public GameObject Visual => packetVisual;
        public void SetFlavor(NoodleFlavor value) => flavor = value;

        public void ResetTutorialPickup()
        {
            respawnAt=0f;
            if(trigger) trigger.enabled=true;
            if(packetVisual) packetVisual.SetActive(true);
        }
        private void Awake()
        {
            trigger = GetComponent<Collider>();
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsAvailable) return;
            var inventory = other.GetComponentInParent<NoodleInventory>();
            if (inventory == null || !inventory.TryCollect(flavor)) return;
            trigger.enabled = false;
            packetVisual.SetActive(false);
            NookoSfx.Play("Pickup", transform.position);
            respawnAt = Time.time + 10f;
        }

        private void Update()
        {
            if (IsAvailable || Time.time < respawnAt) return;
            var occupied = System.Array.ConvertAll(FindObjectsByType<NoodlePickup>(FindObjectsSortMode.None), p => p.transform.position);
            if (!ArenaRules.TryChooseFreeSite(spawnSites, occupied, out var next)) return;
            transform.position = next;
            respawnAt = 0f;
            packetVisual.SetActive(true);
            trigger.enabled = true;
        }
    }
}







