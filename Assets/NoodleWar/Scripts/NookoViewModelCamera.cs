using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NoodleWar
{
    // The local hands use their own depth buffer, so walls cannot cut through them.
    [DisallowMultipleComponent]
    public sealed class NookoViewModelCamera : MonoBehaviour
    {
        const int Layer = 30;
        Camera world, overlay;
        UniversalAdditionalCameraData worldData;
        UnityOnline.UgsPlayer networkPlayer;
        int previousMask;

        public void Setup(Camera camera, params GameObject[] models)
        {
            world=camera;
            foreach(var model in models)
            {
                if(!model)continue;
                foreach(var node in model.GetComponentsInChildren<Transform>(true))node.gameObject.layer=Layer;
                foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    renderer.receiveShadows=false;
                }
            }
            if(overlay)return;
            previousMask=world.cullingMask;
            world.cullingMask &= ~(1<<Layer);
            worldData=world.GetUniversalAdditionalCameraData();
            var obj=new GameObject("Local hands camera",typeof(Camera));
            obj.transform.SetParent(world.transform,false);
            overlay=obj.GetComponent<Camera>();
            overlay.CopyFrom(world);
            overlay.tag="Untagged";
            overlay.cullingMask=1<<Layer;
            overlay.nearClipPlane=.015f;
            overlay.farClipPlane=4f;
            overlay.clearFlags=CameraClearFlags.Depth;
            var data=overlay.GetUniversalAdditionalCameraData();
            data.renderType=CameraRenderType.Overlay;

            data.renderPostProcessing=false;
            data.renderShadows=false;
            worldData.cameraStack.Add(overlay);
            networkPlayer=world.GetComponentInParent<UnityOnline.UgsPlayer>();
        }

        void LateUpdate()
        {
            if(!overlay||!world)return;
            overlay.enabled=world.enabled&&(!networkPlayer||networkPlayer.Alive);
            overlay.fieldOfView=world.fieldOfView;
            overlay.aspect=world.aspect;
        }

        void OnDestroy()
        {
            if(world)world.cullingMask=previousMask;
            if(worldData&&overlay)worldData.cameraStack.Remove(overlay);
            if(overlay)Destroy(overlay.gameObject);
        }
    }
}

