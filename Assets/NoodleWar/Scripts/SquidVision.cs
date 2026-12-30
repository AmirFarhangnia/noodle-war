using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace NoodleWar
{
    public sealed class SquidVision : MonoBehaviour
    {
        float inkUntil = -10f;
        Volume inkVolume;
        VolumeProfile inkProfile;
        UniversalAdditionalCameraData viewData;
        bool originalPost;
        int deathsAtHit;
        CombatHealth health;

        public void SplashInk()
        {
            if(Time.time < inkUntil+2f) return;
            var eye=GetComponent<Camera>();
            if(!eye) return;
            if(!inkVolume)
            {
                viewData=eye.GetUniversalAdditionalCameraData();
                var fx=new GameObject("Squid splash");
                fx.transform.SetParent(eye.transform,false);
                int mask=viewData.volumeLayerMask.value;
                if(mask==0) { Destroy(fx); return; }
                int layer=0;
                while((mask & (1<<layer))==0) layer++;
                fx.layer=layer;
                inkVolume=fx.AddComponent<Volume>();
                inkVolume.isGlobal=true;
                inkVolume.priority=100;
                inkVolume.weight=0;
                inkProfile=ScriptableObject.CreateInstance<VolumeProfile>();
                inkVolume.sharedProfile=inkProfile;
                var blur=inkProfile.Add<DepthOfField>(false);
                blur.mode.Override(DepthOfFieldMode.Bokeh);
                blur.focusDistance.Override(.12f);
                blur.focalLength.Override(48f);
                blur.aperture.Override(2f);
                var split=inkProfile.Add<ChromaticAberration>(false);
                split.intensity.Override(.33f);
                var tint=inkProfile.Add<ColorAdjustments>(false);
                tint.postExposure.Override(-.22f);
                tint.colorFilter.Override(new Color(.94f,.95f,1f));
            }
            health=GetComponentInParent<CombatHealth>();
            deathsAtHit=health ? health.Deaths : 0;
            originalPost=viewData.renderPostProcessing;
            viewData.renderPostProcessing=true;
            inkVolume.enabled=true;
            inkUntil=Time.time+4f;
        }

        void LateUpdate()
        {
            if(!inkVolume || !inkVolume.enabled)return;
            float leftTime=inkUntil-Time.time;
            if(leftTime<=0 || (health && health.Deaths!=deathsAtHit)) { ClearInk(); return; }
            inkVolume.weight=Mathf.SmoothStep(0,1,Mathf.Min((4f-leftTime)/.18f,leftTime/.85f));
        }

        void ClearInk()
        {
            if(!inkVolume || !inkVolume.enabled)return;
            inkVolume.weight=0;
            inkVolume.enabled=false;
            if(viewData) viewData.renderPostProcessing=originalPost;
        }
        void OnDisable()=>ClearInk();
        void OnDestroy()
        {
            ClearInk();
            if(inkVolume) Destroy(inkVolume.gameObject);
            if(inkProfile) Destroy(inkProfile);
        }
    }
}
