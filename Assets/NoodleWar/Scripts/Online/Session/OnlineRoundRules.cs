using Fusion;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;

namespace NoodleWar.Online
{
    public sealed partial class OnlinePlayer
    {
        [Networked] public int Phase { get; set; }
        [Networked] public int RoundNumber { get; set; }
        [Networked] public int Limit { get; set; }
        [Networked] public TickTimer Clock { get; set; }
        [Networked] public int Winner { get; set; }
        [Networked] public NetworkBool Eligible { get; set; }
        private int selected = 3;
        private bool startRequested;

        OnlinePlayer[] Players() => Runner.ActivePlayers.Select(p => OnlinePhysics.GetPlayer(Runner,p))
            .Where(p => p != null).OrderBy(p => p.SpawnSlot).ToArray();

        void AdvanceMatch()
        {
            var players = Players();
            if (Phase == 0)
            {
                if (!startRequested || players.Length < 2) return;
                startRequested = false;
                Runner.SessionInfo.IsOpen = false;
                Limit = selected;
                RoundNumber = 0;
                foreach (var p in players)
                {
                    p.Kills = p.Deaths = 0;
                    p.Eligible = true;
                }
                Prepare(players);
                return;
            }
            if (Phase == 3) return;
            if (players.Length == 1)
            {
                Finish(players, this);
                return;
            }
            if (Phase == 1)
            {
                if (!Clock.Expired(Runner)) return;
                Scatter();
                RoundNumber++;
                Clock = TickTimer.CreateFromSeconds(Runner,150);
                foreach (var p in players)
                {
                    p.Phase = 2;
                    if (p.Eligible) p.StartNextRound();
                }
                return;
            }
            var living = players.Where(p => p.IsAlive).ToArray();
            if (living.Length > 1 && !Clock.Expired(Runner)) return;
            int best = players.Max(p => p.RoundKills);
            var leaders = players.Where(p => p.RoundKills == best && p.Eligible).ToArray();
            Winner = leaders.Length == 1 ? leaders[0].SpawnSlot + 1 : 0;
            if (RoundNumber >= Limit)
            {
                int top = players.Max(p => p.Kills);
                var finalists = players.Where(p => p.Kills == top).ToArray();
                if (finalists.Length == 1)
                {
                    Finish(players, finalists[0]);
                    return;
                }
                foreach (var p in players) p.Eligible = finalists.Contains(p);
            }
            Prepare(players);
        }

        void Prepare(OnlinePlayer[] players)
        {
            Clock = TickTimer.CreateFromSeconds(Runner,10);
            foreach (var p in players) p.Phase = 1;
            foreach (var shot in FindObjectsByType<OnlineProjectile>(FindObjectsSortMode.None))
                if (shot.Runner == Runner) Runner.Despawn(shot.Object);
        }

        void Finish(OnlinePlayer[] players, OnlinePlayer champion)
        {
            Winner = champion.SpawnSlot + 1;
            foreach (var p in players) p.Phase = 3;
        }

        void LateUpdate()
        {
            if (Object == null || !Object.IsValid || !HasInputAuthority) return;
            if (Phase == 0 || Phase == 1 || Phase == 3)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Phase != 2 || IsAlive) return;
            foreach (var target in Players())
            {
                if (!target.IsAlive) continue;
                view.transform.SetPositionAndRotation(target.view.transform.position - target.transform.forward * 3 + Vector3.up,
                    target.view.transform.rotation);
                break;
            }
        }

        void OnGUI()
        {
            if (Object == null || !Object.IsValid || !HasInputAuthority) return;
            var players = Players();
            var host = players.FirstOrDefault(p => p.SpawnSlot == 0);
            if (host == null) return;
            if(Phase==2 && IsAlive && !ScanTimer.ExpiredOrNotRunning(Runner))
                foreach(var other in players)
                {
                    if(other==this || !other.IsAlive)continue;
                    var mark=view.WorldToScreenPoint(other.transform.position+Vector3.up);
                    if(mark.z>0)GUI.Box(new Rect(mark.x-35,Screen.height-mark.y-15,70,30),"RIVAL");
                }
            GUILayout.BeginArea(new Rect(Screen.width/2-160,12,320,350), GUI.skin.box);
            if(host.Phase==0 || host.Phase==1)
            {
                GUILayout.Label("CLASS  "+ (ClassId==1?"SPICY":ClassId==2?"MUSHROOM":"BEEF"));
                if(GUILayout.Button("Spicy - 1.6x speed")) RPC_Class(1);
                if(GUILayout.Button("Mushroom - Q shield")) RPC_Class(2);
                if(GUILayout.Button("Beef - two shots / eat beef +30 HP")) RPC_Class(3);
            }
            if (host.Phase == 0)
            {
                GUILayout.Label("Room " + OnlineSession.Current?.RoomCode + "    Players " + players.Length + "/4");
                if (HasStateAuthority)
                {
                    selected = 3 + 2 * GUILayout.Toolbar((selected-3)/2,new[]{"3","5","7","9"});
                    GUI.enabled = players.Length >= 2;
                    if (GUILayout.Button("Start match")) startRequested = true;
                    GUI.enabled = true;
                }
                else GUILayout.Label("Waiting for host");
            }
            else if (host.Phase == 3) GUILayout.Label("MATCH WINNER   P" + host.Winner);
            else
            {
                int seconds = Mathf.CeilToInt(host.Clock.RemainingTime(Runner) ?? 0);
                GUILayout.Label((host.Phase == 1 ? "Next round" : "Round " + host.RoundNumber + "/" + host.Limit) + "   " + seconds + "s");
                if (host.Phase == 1 && host.RoundNumber > 0) GUILayout.Label(host.Winner == 0 ? "Draw" : "Round winner P" + host.Winner);
                if (Phase == 2 && !IsAlive) GUILayout.Label("SPECTATING");
            }
            if (host.Phase != 2 || Keyboard.current?.tabKey.isPressed == true)
                foreach (var p in players) GUILayout.Label("P" + (p.SpawnSlot+1) + "    Kills " + p.Kills + "    Deaths " + p.Deaths);
            GUILayout.EndArea();
        }
    }
}


