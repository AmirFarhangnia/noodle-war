using System.Collections.Generic;
using UnityEngine;

namespace NoodleWar
{
    public sealed class NookoXray : MonoBehaviour
    {
        private readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Renderer, bool> occlusion = new Dictionary<Renderer, bool>();
        private Material outline;
        private bool reveal;

        public void SetReveal(bool value)
        {
            if (reveal == value) return;
            reveal = value;
            if (!reveal) Clear();
        }

        private void LateUpdate()
        {
            if (!reveal) return;
            if (!outline)
            {
                var shader = Resources.Load<Shader>("NookoVFX/XRayOccluded");
                if (!shader) shader = Shader.Find("NoodleWar/XRayOccluded");
                if (!shader) return;
                outline = new Material(shader);
            }
            foreach (var rival in FindObjectsByType<PracticeRival>(FindObjectsSortMode.None))
                Add(rival.GetComponentsInChildren<Renderer>(true));
            if (UnityOnline.UgsMatch.Instance != null)
                foreach (var player in UnityOnline.UgsMatch.Instance.Players())
                    if (!player.IsOwner && player.Alive) Add(player.GetComponentsInChildren<Renderer>(true));
        }

        private void Add(Renderer[] renderers)
        {
            foreach (var renderer in renderers)
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
                if(originals.ContainsKey(renderer))
                {
                    renderer.allowOcclusionWhenDynamic=false;
                    if(System.Array.IndexOf(renderer.sharedMaterials,outline)>=0)continue;
                }
                var materials = renderer.sharedMaterials;
                if (materials.Length == 0) continue;
                if(!originals.ContainsKey(renderer))
                {
                    originals[renderer] = materials;
                    occlusion[renderer] = renderer.allowOcclusionWhenDynamic;
                }
                renderer.allowOcclusionWhenDynamic=false;
                var withOutline = new Material[materials.Length + 1];
                materials.CopyTo(withOutline, 0);
                withOutline[materials.Length] = outline;
                renderer.sharedMaterials = withOutline;
            }
        }

        private void Clear()
        {
            foreach (var pair in originals)
                if (pair.Key) pair.Key.sharedMaterials = pair.Value;
            foreach(var pair in occlusion)if(pair.Key)pair.Key.allowOcclusionWhenDynamic=pair.Value;
            occlusion.Clear();
            originals.Clear();
        }

        private void OnDisable() => Clear();
        private void OnDestroy()
        {
            Clear();
            if (outline) Destroy(outline);
        }
    }
}

