using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ImportMap3
{
    private const string Dir = "Assets/NoodleWar/Map2/";

    private static bool IsPrototypeBlock(string name)
    {
        return name.StartsWith("Spawn_", StringComparison.Ordinal) &&
                   (name.EndsWith("_LowCover", StringComparison.Ordinal) ||
                    name.EndsWith("_SightBlock", StringComparison.Ordinal) ||
                    name.EndsWith("_TallCover", StringComparison.Ordinal)) ||
               name.StartsWith("North_Route_Cover_", StringComparison.Ordinal) ||
               name.StartsWith("South_Route_Cover_", StringComparison.Ordinal) ||
               name.StartsWith("LoadingYard_Cover_", StringComparison.Ordinal) ||
               name == "LoadingYard_Shortcut_Center" ||
               name.StartsWith("West_Center_Shortcut_", StringComparison.Ordinal) ||
               name.StartsWith("SpiceAlley_Wall_", StringComparison.Ordinal) ||
               name.StartsWith("Spice_Alley_Arch_", StringComparison.Ordinal) ||
               name == "Pillar1" || name == "Pillar2" ||
               name == "Pillar3" || name == "Pillar4";
    }
    [MenuItem("Noodle War/Import map3")]
    public static void Run()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "map3.fbx");
        if (!source) throw new Exception("map3.fbx is missing");
        var model = UnityEngine.Object.Instantiate(source);
        try
        {
            var filters = model.GetComponentsInChildren<MeshFilter>(false)
                .Where(f => f.sharedMesh && f.GetComponent<Renderer>() && f.GetComponent<Renderer>().enabled
                    && !f.name.StartsWith("COL_", StringComparison.Ordinal)
                    && !f.name.StartsWith("LoadingYard_Ramp_", StringComparison.Ordinal)
                    && !IsPrototypeBlock(f.name)
                    && f.name != "Deck1" && f.name != "Deck2"
                    && f.name != "Arena_Floor_48x44m"
                    && !f.transform.GetComponentsInParent<Transform>().Any(t => t.name == "Collision" || t.name == "Markers" ||
                        t.name.StartsWith("Market2_TeaGate", StringComparison.Ordinal)))
                .ToArray();
            var floor = filters.OrderByDescending(f => f.GetComponent<Renderer>().bounds.size.x *
                f.GetComponent<Renderer>().bounds.size.z).First().GetComponent<Renderer>().bounds;
            float factor = 48f / floor.size.x;
            var matrix = Matrix4x4.Scale(Vector3.one * factor) *
                Matrix4x4.Translate(-new Vector3(floor.center.x, floor.max.y, floor.center.z));

            var groups = new Dictionary<string, List<CombineInstance>>();
            foreach (var filter in filters)
            {
                var renderer = filter.GetComponent<Renderer>();
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++)
                {
                    var material = renderer.sharedMaterials[Mathf.Min(i, renderer.sharedMaterials.Length - 1)];
                    string name = material ? material.name : "Default";
                    if (!groups.TryGetValue(name, out var parts)) groups[name] = parts = new List<CombineInstance>();
                    parts.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = i,
                        transform = matrix * filter.transform.localToWorldMatrix });
                }
            }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/NoodleWar/MarketArt/Arena.prefab");
            var current = existing.GetComponentsInChildren<MeshFilter>().Select(f => f.name).ToHashSet();
            if (groups.Keys.Any(k => !current.Contains(k)))
                throw new Exception("map3 material groups do not match the live map prefab");

            foreach (var removed in current.Where(k => !groups.ContainsKey(k)))
            {
                var obsolete = AssetDatabase.LoadAssetAtPath<Mesh>(Dir + removed + ".asset");
                if (!obsolete) throw new Exception("Missing live mesh: " + removed);
                obsolete.Clear();
                EditorUtility.SetDirty(obsolete);
            }

            foreach (var group in groups)
            {
                var asset = AssetDatabase.LoadAssetAtPath<Mesh>(Dir + group.Key + ".asset");
                if (!asset) throw new Exception("Missing live mesh: " + group.Key);
                asset.Clear();
                asset.indexFormat = IndexFormat.UInt32;
                asset.CombineMeshes(group.Value.ToArray(), true, true);
                asset.RecalculateBounds();
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
            foreach (string sceneName in new[] { "GrayboxArena", "OnlineArena", "UnityArena" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity");
                foreach (var collider in UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
                {
                    var mesh = collider.sharedMesh;
                    if (mesh && current.Contains(mesh.name))
                    {
                        collider.sharedMesh = null;
                        if (mesh.vertexCount > 0) collider.sharedMesh = mesh;
                        else collider.enabled = false;
                    }
                }
                Physics.SyncTransforms();
                foreach (var surface in UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
                {
                    surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
                    surface.BuildNavMesh();
                    string path = Dir + "map3_" + sceneName + "Nav.asset";
                    if (surface.navMeshData && !AssetDatabase.Contains(surface.navMeshData))
                        AssetDatabase.CreateAsset(surface.navMeshData, path);
                }
                EditorSceneManager.SaveScene(scene);
                Debug.Log("MAP3_SCENE " + sceneName + " colliders=" +
                    UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Length);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("MAP3_COMPLETE meshes=" + filters.Length + " materials=" + groups.Count + " scale=" + factor);
        }
        finally { UnityEngine.Object.DestroyImmediate(model); }
    }
}
