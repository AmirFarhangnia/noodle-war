using UnityEngine;
using UnityEngine.UI;

namespace NoodleWar
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private NoodleInventory inventory;
        [SerializeField] private CombatHealth health;
        [SerializeField] private Text stats;
        [SerializeField] private Text boost;
        [SerializeField] private Text rivalStats;
        [SerializeField] private Text flavorText;
        [SerializeField] private GameObject[] noodleIcons;
        private Image packetColor;
        private Image slotColor;
        private CombatHealth rival;
        private NoodleInventory rivalInventory;

        private void Start()
        {
            var practiceRival = FindFirstObjectByType<PracticeRival>();
            if (practiceRival != null)
            {
                rival = practiceRival.GetComponent<CombatHealth>();
                rivalInventory = practiceRival.GetComponent<NoodleInventory>();
            }
            packetColor = noodleIcons[0].transform.Find("Packet Red").GetComponent<Image>();
            slotColor = noodleIcons[0].transform.parent.GetComponent<Image>();
        }

        private void LateUpdate(){ NoodleWar.NookoComicUI.Hud(stats,flavorText,boost,rivalStats,slotColor,
                inventory.HasNoodle ? inventory.HeldFlavor : (NoodleFlavor?)null, inventory.Ammo, inventory.ClassId); }
        private void Update()
        {
            noodleIcons[0].SetActive(inventory.HasNoodle);
            if (inventory.HasNoodle) packetColor.color = NoodleFlavorVisuals.PacketColor(inventory.HeldFlavor);
            slotColor.color = inventory.HasNoodle ? new Color(.8f, .55f, .15f, .9f) : new Color(.06f, .08f, .1f, .78f);
            stats.text = $"HEALTH  {Mathf.CeilToInt(health.CurrentHealth)}     NOODLE  {inventory.Count} / 1   SHOTS  {inventory.Ammo}" + (inventory.DoubleReady ? "   DOUBLE READY" : "");
            flavorText.text = inventory.HasNoodle ? (inventory.HeldFlavor.ToString().ToUpperInvariant()+"  |  "+inventory.Ammo+" SHOTS") : "EMPTY - COLLECT A NOODLE";
            string active = "";
            for (int i = 0; i < 5; i++)
            {
                var flavor = (NoodleFlavor)i;
                float remaining = inventory.GetBoostRemaining(flavor);
                if (remaining > 0f) active += $"{flavor.ToString().ToUpperInvariant()} {remaining:0.0}s   ";
            }
            boost.text = active.Length > 0 ? active + " | LMB SHOOT / E EAT / F BASH" : "LMB  SHOOT   ·   E  EAT   ·   F  BASH";
            if (rival != null)
            {
                string held = rivalInventory != null && rivalInventory.HasNoodle ? rivalInventory.HeldFlavor.ToString().ToUpperInvariant() : "EMPTY";
                rivalStats.text = $"RIVAL  {Mathf.CeilToInt(rival.CurrentHealth)} HP   |   {held}   |   KO  {health.Defeats} - {health.Deaths}";
            }
        }
    }
}




