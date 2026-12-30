using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NoodleWar
{
    // The launcher is made of hundreds of rigid pieces but uses only a few materials.
    // Keep its control transforms and colliders; merge only the static visuals.
    internal static class NookoMeshCombiner
    {
        public static void Combine(Transform root, bool castShadows)
        {
            if (!root) return;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var originals = new List<MeshRenderer>();
            var toRoot = root.worldToLocalMatrix;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.enabled || !filter.sharedMesh || !filter.gameObject.activeInHierarchy) continue;
                var materials = renderer.sharedMaterials;
                var mesh = filter.sharedMesh;
                int count = Mathf.Min(mesh.subMeshCount, materials.Length);
                bool included = false;
                for (int i = 0; i < count; i++)
                {
                    var material = materials[i];
                    if (!material) continue;
                    if (!groups.TryGetValue(material, out var instances))
                    {
                        instances = new List<CombineInstance>();
                        groups.Add(material, instances);
                    }
                    instances.Add(new CombineInstance
                    {
                        mesh = mesh,
                        subMeshIndex = i,
                        transform = toRoot * filter.transform.localToWorldMatrix
                    });
                    included = true;
                }
                if (included) originals.Add(renderer);
            }
            if (originals.Count < 10) return;
            foreach (var pair in groups)
            {
                var mesh = new Mesh { name = "Combined launcher " + pair.Key.name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true, false);
                var obj = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                obj.transform.SetParent(root, false);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            foreach (var renderer in originals) renderer.enabled = false;
        }
    }
}
