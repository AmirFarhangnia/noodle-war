using UnityEngine;
using UnityEngine.UI;

namespace NoodleWar.UnityOnline
{
    public sealed class UgsHud : MonoBehaviour
    {
        [SerializeField] private UgsPlayer player;
        [SerializeField] private Text stats;
        [SerializeField] private Text boost;
        [SerializeField] private Text room;
        [SerializeField] private Text flavorText;
        [SerializeField] private GameObject noodleIcon;
        [SerializeField] private Image packetColor;
        [SerializeField] private Image slotColor;

        private void LateUpdate(){ if(player==null || !player.IsSpawned || !player.IsOwner)return; NoodleWar.NookoComicUI.Hud(stats,flavorText,boost,room,slotColor,
                player.HasNoodle ? player.HeldFlavor : (NoodleFlavor?)null, player.Ammo, player.ClassId); }
        private void Update()
        {
            if (player == null || !player.IsSpawned || !player.IsOwner) return;
            noodleIcon.SetActive(player.HasNoodle);
            if (player.HasNoodle) packetColor.color = NoodleFlavorVisuals.PacketColor(player.HeldFlavor);
            slotColor.color = player.HasNoodle ? new Color(.8f, .55f, .15f, .9f) : new Color(.06f, .08f, .1f, .78f);
            stats.text = $"HEALTH  {player.Health}     NOODLE  {(player.HasNoodle ? 1 : 0)} / 1   SHOTS  {player.Ammo}" +
                (player.DoubleReady ? "   DOUBLE READY" : "");
            flavorText.text = player.HasNoodle ? (player.HeldFlavor.ToString().ToUpperInvariant()+"  |  "+player.Ammo+" SHOTS") : "EMPTY - COLLECT A NOODLE";
            string active = "";
            for (int i = 0; i < 5; i++)
            {
                var flavor = (NoodleFlavor)i;
                float remaining = player.RemainingBoost(flavor);
                if (remaining > 0) active += $"{flavor.ToString().ToUpperInvariant()} {remaining:0.0}s   ";
            }
            if (player.ClassId == 2) active += "Q SHIELD " + Mathf.CeilToInt(player.ShieldCooldown) + "s   ";
            boost.text = active + "LMB SHOOT   ·   E EAT   ·   F BASH   ·   ESC ROOM";
            room.text = $"ROOM {UgsSession.Current?.RoomCode}   |   KO {player.Kills} - {player.Deaths}";
        }
    }
}


