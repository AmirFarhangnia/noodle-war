using System;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleWar.UnityOnline
{
    public struct UgsPacketState : INetworkSerializable, IEquatable<UgsPacketState>
    {
        public Vector3 Position;
        public double ReadyAt;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref ReadyAt);
        }
        public bool Equals(UgsPacketState other) => Position.Equals(other.Position) && ReadyAt.Equals(other.ReadyAt);
    }

    public sealed class UgsMatch : NetworkBehaviour
    {
        public static UgsMatch Instance { get; private set; }
        public readonly NetworkVariable<int> Phase = new NetworkVariable<int>(); // 0 room, 1 class, 2 battle, 3 results
        public readonly NetworkVariable<int> Round = new NetworkVariable<int>();
        public readonly NetworkVariable<int> Limit = new NetworkVariable<int>(3);
        public readonly NetworkVariable<int> Winner = new NetworkVariable<int>();
        public readonly NetworkVariable<double> ClockEnd = new NetworkVariable<double>();
        public readonly NetworkList<UgsPacketState> Packets = new NetworkList<UgsPacketState>();

        private readonly GameObject[] packetViews = new GameObject[ArenaRules.Count];
        private Vector3[] spawnSites;
        private bool startRequested;
        private int selected = 3;

        public double Now => NetworkManager != null ? NetworkManager.ServerTime.Time : Time.timeAsDouble;
        public UgsPlayer[] Players() => FindObjectsByType<UgsPlayer>(FindObjectsSortMode.None)
            .Where(p => p.IsSpawned).OrderBy(p => p.Slot).ToArray();

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer) { Phase.Value = 0; Round.Value = 0; Winner.Value = 0; }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            foreach (var packet in packetViews) if (packet) Destroy(packet);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) { Advance(); Collect(); }
            DrawPackets();
        }

        private void Advance()
        {
            var players = Players();
            if (Phase.Value == 0)
            {
                if (!startRequested || players.Length < 2) return;
                startRequested = false;
                Limit.Value = selected;
                Round.Value = 0;
                Winner.Value = 0;
                foreach (var p in players) p.ResetMatchServer();
                Prepare();
                return;
            }
            if (Phase.Value == 3) return;
            if (players.Length == 0) return;
            if (players.Length == 1) { Finish(players[0]); return; }
            if (Phase.Value == 1)
            {
                if (Now < ClockEnd.Value) return;
                Scatter(players);
                Round.Value++;
                ClockEnd.Value = Now + 150;
                Phase.Value = 2;
                foreach (var p in players) p.StartRoundServer();
                return;
            }
            if (players.Count(p => p.Alive) > 1 && Now < ClockEnd.Value) return;
            var survivor = players.Count(p => p.Alive) == 1 ? players.First(p => p.Alive) : null;
            var bestRound = players.Max(p => p.RoundKills);
            var roundLeaders = players.Where(p => p.Eligible && p.RoundKills == bestRound).ToArray();
            Winner.Value = survivor != null ? survivor.Slot + 1 :
                roundLeaders.Length == 1 ? roundLeaders[0].Slot + 1 : 0;
            if (Round.Value >= Limit.Value)
            {
                int best = players.Max(p => p.Kills);
                var finalists = players.Where(p => p.Kills == best).ToArray();
                if (finalists.Length == 1) { Finish(finalists[0]); return; }
                foreach (var p in players) p.SetEligibleServer(finalists.Contains(p));
            }
            Prepare();
        }

        private void Prepare()
        {
            Phase.Value = 1;
            ClockEnd.Value = Now + 10;
            foreach (var shot in FindObjectsByType<UgsProjectile>(FindObjectsSortMode.None))
                if (shot.IsSpawned) shot.NetworkObject.Despawn();
        }

        private void Finish(UgsPlayer champion)
        {
            Winner.Value = champion.Slot + 1;
            Phase.Value = 3;
        }

        private void Scatter(UgsPlayer[] players)
        {
            var starts = players.Select(p => UgsSession.SpawnPosition(p.Slot)).ToArray();
            if (!ArenaRules.TryGetSites(UgsSession.SpawnPosition(0), starts, out spawnSites))
            {
                Debug.LogError("Unity market could not find twenty reachable noodle spawn sites.");
                return;
            }
            var positions = ArenaRules.ChooseSites(spawnSites, ArenaRules.Count);
            Packets.Clear();
            for (int i = 0; i < ArenaRules.Count; i++)
                Packets.Add(new UgsPacketState { Position = positions[i], ReadyAt = 0 });
        }

        private void Collect()
        {
            if (Phase.Value != 2 || Packets.Count != ArenaRules.Count) return;
            // Return a collected packet at a free site only when its ten-second timer expires.
            for (int i = 0; i < Packets.Count; i++)
            {
                var state = Packets[i];
                if (state.ReadyAt == 0 || state.ReadyAt > Now) continue;
                var occupied = new Vector3[Packets.Count];
                for (int j = 0; j < Packets.Count; j++) occupied[j] = Packets[j].Position;
                if (!ArenaRules.TryChooseFreeSite(spawnSites, occupied, out var next)) continue;
                state.Position = next;
                state.ReadyAt = 0;
                Packets[i] = state;
            }
            foreach (var player in Players())
            {
                if (!player.Alive || player.HasNoodle) continue;
                for (int i = 0; i < Packets.Count; i++)
                {
                    var state = Packets[i];
                    if (state.ReadyAt != 0) continue;
                    var delta = player.transform.position - state.Position;
                    if (Mathf.Abs(delta.y) > 1.25f || delta.x * delta.x + delta.z * delta.z > .81f) continue;
                    if (player.CollectServer(ArenaRules.Flavor(i)))
                    {
                        state.ReadyAt = Now + 10;
                        Packets[i] = state;
                    }
                    break;
                }
            }
        }

        private void DrawPackets()
        {
            if (Packets.Count != ArenaRules.Count) return;
            var source = Resources.Load<GameObject>("NookoArt/noodles");
            if (!source) return;
            for (int i = 0; i < ArenaRules.Count; i++)
            {
                if (!packetViews[i])
                {
                    var holder = new GameObject("Unity Market " + ArenaRules.Flavor(i));
                    packetViews[i] = holder;
                    var packet = Instantiate(source, holder.transform, false);
                    foreach (var r in packet.GetComponentsInChildren<Renderer>(true))
                    {
                        r.enabled = r.name.Contains(ArenaRules.Flavor(i).ToString());
                        if (!r.enabled) continue;
                        r.transform.localPosition = Vector3.zero;
                        r.sharedMaterial = NWPracticeArt.Print(ArenaRules.Flavor(i));
                    }
                    ArenaPresentation.FitPacket(packet);
                }
                packetViews[i].transform.position = Packets[i].Position + Vector3.up * (.42f + .08f * Mathf.Sin(Time.time * 2f + i));
                packetViews[i].transform.Rotate(Vector3.up, 70f * Time.deltaTime, Space.World);
                packetViews[i].SetActive(Phase.Value == 2 && Packets[i].ReadyAt == 0);
            }
        }

        private void OnGUI() {
 NoodleWar.NookoComicUI.ApplyGUI();
            if (!IsSpawned || UgsSession.Current == null || UgsSession.Current.LocalPlayer == null) return;
            if (UgsSession.Current.MenuOpen) return;
            var local = UgsSession.Current.LocalPlayer;
            var players = Players();
            var oldMatrix = GUI.matrix;
            var oldSkin = GUI.skin;
            float uiScale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * uiScale);
            try
            {
                bool choosing = Phase.Value == 0 || Phase.Value == 1;
                bool scoreboard = Keyboard.current?.tabKey.isPressed == true;
                if (Phase.Value == 1)
                {
                    int secondsLeft = Mathf.CeilToInt((float)Math.Max(0, ClockEnd.Value - Now));
                    int chosenClass = NookoComicUI.DrawClassSelection("Round " + Round.Value + " of " + Limit.Value,
                        secondsLeft, local.ClassId);
                    if (chosenClass > 0) local.ChangeClassRpc(chosenClass);
                    return;
                }
                if (Phase.Value == 2 && local.Alive && !scoreboard)
                {
                    var clockStyle = new GUIStyle(GUI.skin.button);
                    clockStyle.fontSize = 32;
                    clockStyle.alignment = TextAnchor.MiddleCenter;
                    clockStyle.normal.textColor = NookoComicUI.Ink;
                    int timeLeft = Mathf.CeilToInt((float)Math.Max(0, ClockEnd.Value - Now));
                    GUI.Box(new Rect(690, 18, 220, 60), timeLeft.ToString(), clockStyle);
                    return;
                }
                if (Phase.Value == 0)
                {
                    DrawLobby(players);
                    return;
                }
                var area = new Rect(570, choosing ? 95 : 135, 460, choosing ? 610 : 450);
                GUILayout.BeginArea(area, GUI.skin.box);
                try
                {
                    if (choosing)
                    {
                        GUILayout.Label(Phase.Value == 0 ? "CHOOSE YOUR CLASS" : "NEXT ROUND · CHOOSE CLASS");
                        GUILayout.Label("Current  " + (local.ClassId == 1 ? "SPICY" : local.ClassId == 2 ? "MUSHROOM" : "BEEF"));
                        if (GUILayout.Button("SPICY  ·  Speed")) local.ChangeClassRpc(1);
                        if (GUILayout.Button("MUSHROOM  ·  Shield")) local.ChangeClassRpc(2);
                        if (GUILayout.Button("BEEF  ·  Two shots")) local.ChangeClassRpc(3);
                    }
                    if (Phase.Value == 3)
                    {
                        GUILayout.Label("MATCH WINNER  P" + Winner.Value);
                        if (GUILayout.Button("BACK TO MENU")) _ = UgsSession.Current.LeaveAsync();
                    }
                    else
                    {
                        int seconds = Mathf.CeilToInt((float)Math.Max(0, ClockEnd.Value - Now));
                        GUILayout.Label((Phase.Value == 1 ? "NEXT ROUND" : "ROUND " + Round.Value + "/" + Limit.Value) + "    " + seconds + "s");
                        if (Phase.Value == 1 && Round.Value > 0) GUILayout.Label(Winner.Value == 0 ? "Draw" : "Round winner P" + Winner.Value);
                        if (Phase.Value == 2 && !local.Alive) GUILayout.Label("SPECTATING");
                    }
                    if (Phase.Value != 2 || scoreboard)
                    {
                        GUILayout.Space(8);
                        foreach (var p in players) GUILayout.Label("P" + (p.Slot + 1) + "    Kills " + p.Kills + "    Deaths " + p.Deaths);
                    }
                }
                finally { GUILayout.EndArea(); }
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.skin = oldSkin;
            }
        }

        private void DrawLobby(UgsPlayer[] players)
        {
            var old = GUI.color;
            var card = new Rect(560, 220, 480, 340);
            GUI.color = NookoComicUI.Ink;
            GUI.DrawTexture(card, Texture2D.whiteTexture);
            GUI.color = NookoComicUI.Paper;
            GUI.DrawTexture(new Rect(card.x + 5, card.y + 5, card.width - 10, card.height - 10), Texture2D.whiteTexture);
            GUI.color = NookoComicUI.Ink;
            var title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 23 };
            title.normal.textColor = NookoComicUI.Ink;
            GUI.Label(new Rect(585, 242, 430, 42), "ROOM  " + UgsSession.Current.RoomCode + "    PLAYERS  " + players.Length + "/4", title);
            var small = new GUIStyle(title) { fontSize = 20 };
            GUI.Label(new Rect(585, 300, 430, 34), "ROUNDS", small);
            int currentRoundChoice = (selected - 3) / 2;
            string[] roundLabels = { "3 ROUNDS", "5 ROUNDS", "7 ROUNDS", "9 ROUNDS" };
            for (int i = 0; i < roundLabels.Length; i++)
            {
                var option = new Rect(585 + i * 108, 342, 106, 54);
                GUI.color = NookoComicUI.Ink;
                GUI.DrawTexture(option, Texture2D.whiteTexture);
                GUI.color = i == currentRoundChoice ? NookoComicUI.Yellow : new Color(.93f, .88f, .72f);
                GUI.DrawTexture(new Rect(option.x + 3, option.y + 3, option.width - 6, option.height - 6), Texture2D.whiteTexture);
                GUI.color = Color.white;
                var optionStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
                optionStyle.normal.background = null;
                optionStyle.hover.background = null;
                optionStyle.active.background = null;
                optionStyle.normal.textColor = NookoComicUI.Red;
                optionStyle.hover.textColor = NookoComicUI.Red;
                optionStyle.active.textColor = NookoComicUI.Red;
                if (GUI.Button(option, roundLabels[i], optionStyle)) currentRoundChoice = i;
            }
            selected = 3 + 2 * currentRoundChoice;
            bool wasEnabled = GUI.enabled;
            GUI.enabled = IsServer && players.Length >= 2;
            var start = new Rect(585, 420, 430, 72);
            GUI.color = NookoComicUI.Ink;
            GUI.DrawTexture(start, Texture2D.whiteTexture);
            GUI.color = NookoComicUI.Yellow;
            GUI.DrawTexture(new Rect(start.x + 4, start.y + 4, start.width - 8, start.height - 8), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var startStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = 28 };
            startStyle.normal.background = null;
            startStyle.hover.background = null;
            startStyle.active.background = null;
            startStyle.normal.textColor = NookoComicUI.Red;
            startStyle.hover.textColor = NookoComicUI.Red;
            startStyle.active.textColor = NookoComicUI.Red;
            if (GUI.Button(start, IsServer ? "START MATCH" : "WAITING FOR HOST", startStyle)) startRequested = true;
            GUI.enabled = wasEnabled;
            GUI.color = old;
        }
    }
}








