using UnityEngine;
using UnityEngine.AI;
using System.Linq;

namespace NoodleWar
{
    public sealed class ArenaPresentation : MonoBehaviour
    {
        NavMeshAgent agent;
        Transform model;
        Renderer[] soles;



        Vector3 home;
        float phase, blend;
        RivalPose pose;
        static Bounds BoundsOf(Renderer[] parts)
        {
            var b=parts[0].bounds;
            foreach(var r in parts) b.Encapsulate(r.bounds);
            return b;
        }

        public static void FitPacket(GameObject packet)
        {
            var parts=packet.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
            if(parts.Length==0)return;
            var b=BoundsOf(parts);
            if(b.size.y<.0001f)return;
            packet.transform.localScale*=.735f/b.size.y;
            packet.transform.position+=packet.transform.parent.position+Vector3.up*.39f-BoundsOf(parts).center;
            var spin=new GameObject("Packet spin").transform;
            spin.SetParent(packet.transform.parent,false);
            spin.position=BoundsOf(parts).center;
            packet.transform.SetParent(spin,true);
            spin.gameObject.AddComponent<PacketFacing>();
        }

        public void Bind(GameObject actor)
        {
            agent=GetComponent<NavMeshAgent>();
            model=actor.transform;
            foreach(var a in actor.GetComponentsInChildren<Animation>(true)){a.Stop();a.enabled=false;}
            var pieces=actor.GetComponentsInChildren<Renderer>();
            var feet=soles=pieces.Where(r=>r.name.Contains("Sole")).ToArray();
            var rim=pieces.FirstOrDefault(r=>r.name.Contains("RolledRim"));
            if(feet.Length>0 && rim)
            {
                var hips=actor.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("_Hip_")).ToArray();
                var pivot=hips.Length==2 ? (hips[0].position+hips[1].position)*.5f : BoundsOf(feet).center;
                var axis=rim.bounds.center-pivot;
                model.rotation=Quaternion.FromToRotation(axis,Vector3.up)*model.rotation;
                var toe=Vector3.ProjectOnPlane(BoundsOf(feet).center-rim.bounds.center,Vector3.up);
                if(toe.sqrMagnitude>.0001f) model.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(toe,transform.forward,Vector3.up),Vector3.up)*model.rotation;
            }
            if(pieces.Length==0)return;
            model.localScale*=1.8f/Mathf.Max(.001f,BoundsOf(pieces).size.y);
            var bounds=BoundsOf(pieces);
            model.position+=transform.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            home=model.localPosition;
            var nodes=actor.GetComponentsInChildren<Transform>();
            var legs=pieces.Where(r=>r.name.StartsWith("Leg") && r.name.Length>3 && char.IsDigit(r.name[3])).ToList();
            foreach(var hip in nodes.Where(t=>t.name.Contains("_Hip_")))
            {
                var sole=feet.FirstOrDefault(r=>r.transform.IsChildOf(hip));
                if(!sole || legs.Count==0)continue;
                var shin=legs.OrderBy(r=>(r.bounds.center-hip.position).sqrMagnitude).First();
                legs.Remove(shin);
                var joint=new GameObject("Shin_"+hip.name).transform;
                joint.SetParent(transform,false);
                joint.position=hip.position;
                joint.rotation=hip.rotation;
                shin.transform.SetParent(joint,true);
                var ankle=shin.bounds.center*2-hip.position;
                stride.Add(new Foot{shoe=hip,sole=sole,shin=joint,anchor=transform.InverseTransformPoint(hip.position),
                    ankle=hip.InverseTransformPoint(ankle),length=Vector3.Distance(hip.position,ankle),bindRotation=Quaternion.Inverse(transform.rotation)*joint.rotation,bindDirection=transform.InverseTransformDirection((ankle-hip.position).normalized),bindScale=joint.localScale});
            }
            lastPosition=transform.position;
            pose=gameObject.AddComponent<RivalPose>();
            pose.Setup(model);
        }
        readonly System.Collections.Generic.List<Foot> stride=new System.Collections.Generic.List<Foot>();
        Vector3 lastPosition;
        sealed class Foot
        {
            public Transform shoe, shin;
            public Vector3 anchor, ankle;
            public float length;
            public Renderer sole;
            public Quaternion bindRotation;
            public Vector3 bindDirection, bindScale;
        }
        void LateUpdate()
        {
            if(!model || !agent || !agent.isOnNavMesh || !pose)return;
            var step=Vector3.ProjectOnPlane(transform.position-lastPosition,Vector3.up);
            lastPosition=transform.position;
            float distance=step.magnitude;
            if(distance<1f)phase+=distance*6.28f;
            blend=Mathf.MoveTowards(blend,Mathf.Clamp01(agent.velocity.magnitude/1.8f),Time.deltaTime*6f);
            model.localPosition=home+Vector3.up*(.026f*blend*Mathf.Cos(2*phase)+.008f*Mathf.Sin(Time.time*3));
            pose.Aim(phase,blend);
            var heading=Vector3.ProjectOnPlane(agent.velocity,Vector3.up).normalized;
            foreach(var leg in stride)
            {
                float t=Mathf.Repeat(phase/(2*Mathf.PI)+(leg.shoe.name.Contains("_L")?0:.5f),1);
                float forward=t<.5f ? .23f-.92f*t : Mathf.SmoothStep(-.23f,.23f,(t-.5f)*2);
                float lift=t<.5f ? 0 : .09f*Mathf.Pow(Mathf.Sin((t-.5f)*2*Mathf.PI),2);
                leg.shoe.position=transform.TransformPoint(leg.anchor)+heading*(forward*blend);
                float floor=transform.position.y;
                var probe=leg.sole.bounds.center;
                probe.y=floor+.42f;
                if(Physics.Raycast(probe,Vector3.down,out var hit,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform))floor=hit.point.y;
                leg.shoe.position+=Vector3.up*(floor+lift*blend-leg.sole.bounds.min.y);
                var start=transform.TransformPoint(leg.anchor)+model.position-transform.TransformPoint(home);
                var end=leg.shoe.TransformPoint(leg.ankle);
                leg.shin.position=start;
                leg.shin.rotation=Quaternion.FromToRotation(transform.TransformDirection(leg.bindDirection),(end-start).normalized)*transform.rotation*leg.bindRotation;
                leg.shin.localScale=new Vector3(leg.bindScale.x,leg.bindScale.y*Mathf.Clamp((end-start).magnitude/Mathf.Max(.001f,leg.length),.85f,1.15f),leg.bindScale.z);
            }
        }
    }


    internal sealed class PacketFacing : MonoBehaviour
    {
        void LateUpdate()
        {
            transform.Rotate(Vector3.up,75f*Time.deltaTime,Space.World);
        }
    }
}





