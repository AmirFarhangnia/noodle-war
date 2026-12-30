using UnityEngine;
using System.Linq;

namespace NoodleWar
{
    public sealed class RivalPose : MonoBehaviour
    {
        Transform weapon, muzzle;
        Transform[] upper, lower, hands;
        Quaternion[] upperBind, lowerBind, handBind;
        Vector3[] elbows, wrists;
        float kick;
        Quaternion[] palmBind;
        Vector3[] palmOffset;
        public void Recoil() => kick=1;
        public void Setup(Transform model)
        {
            var nodes=model.GetComponentsInChildren<Transform>();
            upper=nodes.Where(t=>t.name.Contains("_Arm_")).OrderBy(t=>t.name).ToArray();
            lower=nodes.Where(t=>t.name.Contains("_Forearm_")).OrderBy(t=>t.name).ToArray();
            hands=nodes.Where(t=>t.name.Contains("_Hand_")).OrderBy(t=>t.name).ToArray();
            if(upper.Length!=2 || lower.Length!=2 || hands.Length!=2)return;
            var prefab=Resources.Load<GameObject>("NookoArt/Launcher");
            if(!prefab)return;
            weapon=Instantiate(prefab,transform,false).transform;
            weapon.localScale*=1.05f;
            NookoMeshCombiner.Combine(weapon,false);
            muzzle=weapon.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.StartsWith("NW_Muzzle"));
            upperBind=upper.Select(t=>t.localRotation).ToArray();
            lowerBind=lower.Select(t=>t.localRotation).ToArray();
            handBind=hands.Select(t=>t.localRotation).ToArray();
            palmBind=hands.Select(t=>Quaternion.Inverse(transform.rotation)*t.rotation).ToArray();
            palmOffset=hands.Select(t=>{ var r=t.GetComponentsInChildren<Renderer>().FirstOrDefault(x=>x.name.StartsWith("Palm") || x.name.StartsWith("Glove")); return r?t.InverseTransformPoint(r.bounds.center):Vector3.zero; }).ToArray();
            elbows=lower.Select(t=>t.localPosition).ToArray();
            wrists=hands.Select(t=>t.localPosition).ToArray();
        }
        public void Aim(float gait,float weight)
        {
            if(!weapon)return;
            kick=Mathf.MoveTowards(kick,0,Time.deltaTime*6);
            float sway=Mathf.Sin(gait)*weight;
            float breath=Mathf.Sin(Time.time*3)*.012f;
            weapon.localPosition=new Vector3(.32f+sway*.022f,.91f+breath+.022f*weight*Mathf.Cos(2*gait),.52f-.07f*kick);
            weapon.localRotation=Quaternion.Euler(-8*kick+2*sway,-9,3*sway);
            for(int i=0;i<2;i++)
            {
                bool right=upper[i].name.Contains("_R");
                upper[i].localRotation=upperBind[i];
                lower[i].localRotation=lowerBind[i];
                hands[i].localRotation=handBind[i];
                lower[i].localPosition=elbows[i];
                hands[i].localPosition=wrists[i];
                Vector3 goal=weapon.TransformPoint(right?new Vector3(.037f,.014f,-.044f):new Vector3(-.044f,.017f,.17f));
                Quaternion palmRotation=weapon.rotation*palmBind[i];
                goal-=palmRotation*Vector3.Scale(palmOffset[i],hands[i].lossyScale);
                Vector3 shoulder=upper[i].position;
                Vector3 elbow=Vector3.Lerp(shoulder,goal,.49f)+transform.right*(right?.18f:-.15f)-Vector3.up*.21f;
                upper[i].rotation=Quaternion.FromToRotation(lower[i].position-shoulder,elbow-shoulder)*upper[i].rotation;
                lower[i].position=elbow;
                lower[i].rotation=Quaternion.FromToRotation(hands[i].position-elbow,goal-elbow)*lower[i].rotation;
                hands[i].position=goal;
                hands[i].rotation=palmRotation;
            }
        }
        public bool HasWeapon => weapon != null;
        public Transform Barrel => muzzle;
    }
}




