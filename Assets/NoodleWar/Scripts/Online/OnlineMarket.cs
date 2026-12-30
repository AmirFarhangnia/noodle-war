using Fusion;
using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System.Linq;

namespace NoodleWar.Online
{
    public sealed partial class OnlinePlayer
    {
        const int PacketCount=ArenaRules.Count;
        [Networked,Capacity(PacketCount)] NetworkArray<Vector3> Places => default;
        [Networked,Capacity(PacketCount)] NetworkArray<TickTimer> Refill => default;
        [Networked] int MarketRound {get;set;}
        readonly GameObject[] packets=new GameObject[PacketCount];
        int shownRound;
        static NoodleFlavor TypeAt(int i) => ArenaRules.Flavor(i);

        void Scatter()
        {
            var starts=Players().Select(p=>OnlineSession.SpawnPosition(p.SpawnSlot)).ToArray();
            if(!ArenaRules.Layout(OnlineSession.SpawnPosition(0),starts,out var points))
            {
                Debug.LogError("Market: insufficient reachable locations");
                return;
            }
            for(int i=0;i<PacketCount;i++){Places.Set(i,points[i]);Refill.Set(i,default);}
            MarketRound++;
        }
        void CollectPackets()
        {
            if(MarketRound==0 || Phase!=2)return;
            foreach(var id in Runner.ActivePlayers)
            {
                var p=OnlinePhysics.GetPlayer(Runner,id);
                if(!p || !p.IsAlive || p.HasNoodle)continue;
                for(int i=0;i<PacketCount;i++)
                {
                    if(!Refill[i].ExpiredOrNotRunning(Runner))continue;
                    var delta=p.transform.position-Places[i];
                    if(Mathf.Abs(delta.y)>1.25f || delta.x*delta.x+delta.z*delta.z>.81f)continue;
                    if(p.TryCollect(TypeAt(i))) Refill.Set(i,TickTimer.CreateFromSeconds(Runner,5));
                    break;
                }
            }
        }
        void DrawPackets()
        {
            if(SpawnSlot!=0 || MarketRound==0)return;
            if(shownRound!=MarketRound)
            {
                var prefab=Resources.Load<GameObject>("NookoArt/noodles");
                if(!prefab)return;
                for(int i=0;i<PacketCount;i++)
                {
                    if(!packets[i])
                    {
                        var holder=new GameObject("Market "+TypeAt(i));
                        holder.transform.SetParent(Runner.transform,false);
                        packets[i]=holder;
                        var packet=Instantiate(prefab,holder.transform,false);
                        foreach(var r in packet.GetComponentsInChildren<Renderer>())
                        {
                            r.enabled=r.name.Contains(TypeAt(i).ToString());
                            if(!r.enabled)continue;
                            r.transform.localPosition=Vector3.zero;
                            r.sharedMaterial=NWPracticeArt.Print(TypeAt(i));
                        }
                        ArenaPresentation.FitPacket(packet);
                    }
                    packets[i].transform.position=Places[i]+Vector3.up*.42f;
                }
                shownRound=MarketRound;
            }
            for(int i=0;i<PacketCount;i++)
                if(packets[i]) packets[i].SetActive(Phase==2 && Refill[i].ExpiredOrNotRunning(Runner));
        }
    }
}

