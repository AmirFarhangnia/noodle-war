using System;
using System.Collections.Generic;
using System.Linq;
using NoodleWar.Online;
using NoodleWar.UnityOnline;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class UgsMigrationBuilder
{
    private const string SourcePlayer = "Assets/NoodleWar/Prefabs/Online/OnlinePlayer.prefab";
    private const string SourceProjectile = "Assets/NoodleWar/Prefabs/Online/OnlineSpicyProjectile.prefab";
    private const string ResourceFolder = "Assets/Resources/UgsOnline";
    private const string TargetPlayer = ResourceFolder + "/UgsPlayer.prefab";
    private const string TargetProjectile = ResourceFolder + "/UgsProjectile.prefab";
    private const string TargetArena = "Assets/Scenes/UnityArena.unity";

    public static string Build()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != "Assets/Scenes/MainMenu.unity" || active.isDirty)
            return "Open and save MainMenu before running the migration builder.";
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(ResourceFolder)) AssetDatabase.CreateFolder("Assets/Resources", "UgsOnline");
        CreatePlayer();
        CreateProjectile();
        CreateArena();
        ConvertMenu();
        AddBuildScene(TargetArena);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "Created UnityArena, UgsPlayer and UgsProjectile; switched MainMenu to UgsMenu.";
    }

    private static void CreatePlayer()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetPlayer) == null && !AssetDatabase.CopyAsset(SourcePlayer, TargetPlayer))
            throw new InvalidOperationException("Could not duplicate player prefab.");
        var root = PrefabUtility.LoadPrefabContents(TargetPlayer);
        try
        {
            var oldPlayer = root.GetComponent<OnlinePlayer>();
            var oldHud = root.GetComponentInChildren<OnlineHud>(true);
            if (oldPlayer == null || oldHud == null) throw new InvalidOperationException("Original player references missing.");
            string[] fields = { "view", "listener", "viewModel", "muzzle", "hud", "body", "bodyRenderer",
                "heldPacket", "heldRenderer", "feedback" };
            var playerRefs = References(oldPlayer, fields);
            string[] hudFields = { "stats", "boost", "room", "flavorText", "noodleIcon", "packetColor", "slotColor" };
            var hudRefs = References(oldHud, hudFields);
            var hudObject = oldHud.gameObject;
            UnityEngine.Object.DestroyImmediate(oldHud, true);
            UnityEngine.Object.DestroyImmediate(oldPlayer, true);
            RemoveFusion(root);
            if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
            if (root.GetComponent<UgsOwnerTransform>() == null) root.AddComponent<UgsOwnerTransform>();
            var player = root.GetComponent<UgsPlayer>() ?? root.AddComponent<UgsPlayer>();
            Assign(player, playerRefs);
            var hud = hudObject.GetComponent<UgsHud>() ?? hudObject.AddComponent<UgsHud>();
            hudRefs.Add("player", player);
            Assign(hud, hudRefs);
            PrefabUtility.SaveAsPrefabAsset(root, TargetPlayer);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void CreateProjectile()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetProjectile) == null && !AssetDatabase.CopyAsset(SourceProjectile, TargetProjectile))
            throw new InvalidOperationException("Could not duplicate projectile prefab.");
        var root = PrefabUtility.LoadPrefabContents(TargetProjectile);
        try
        {
            var old = root.GetComponent<OnlineProjectile>();
            if (old == null) throw new InvalidOperationException("Original projectile references missing.");
            var visual = References(old, new[] { "packetVisual" });
            UnityEngine.Object.DestroyImmediate(old, true);
            RemoveFusion(root);
            if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
            if (root.GetComponent<NetworkTransform>() == null) root.AddComponent<NetworkTransform>();
            var shot = root.GetComponent<UgsProjectile>() ?? root.AddComponent<UgsProjectile>();
            Assign(shot, visual);
            PrefabUtility.SaveAsPrefabAsset(root, TargetProjectile);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void CreateArena()
    {
        if (!System.IO.File.Exists(TargetArena) && !AssetDatabase.CopyAsset("Assets/Scenes/OnlineArena.unity", TargetArena))
            throw new InvalidOperationException("Could not duplicate arena scene.");
        var scene = EditorSceneManager.OpenScene(TargetArena, OpenSceneMode.Additive);
        try
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var pickup in root.GetComponentsInChildren<OnlinePickup>(true))
                    UnityEngine.Object.DestroyImmediate(pickup.gameObject);
                RemoveFusion(root);
            }
            if (!scene.GetRootGameObjects().Any(g => g.name == "Unity Match"))
            {
                var match = new GameObject("Unity Match");
                SceneManager.MoveGameObjectToScene(match, scene);
                match.AddComponent<NetworkObject>();
                match.AddComponent<UgsMatch>();
            }
            EditorSceneManager.SaveScene(scene);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static void ConvertMenu()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var old = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<OnlineMenu>(true)).FirstOrDefault();
        if (old == null) throw new InvalidOperationException("OnlineMenu missing from MainMenu scene.");
        var refs = References(old, new[] { "inputActions", "hostButton", "joinButton", "practiceButton", "testButton", "codeField", "status" });
        var target = old.gameObject;
        UnityEngine.Object.DestroyImmediate(old);
        var menu = target.GetComponent<UgsMenu>() ?? target.AddComponent<UgsMenu>();
        Assign(menu, refs);
        EditorSceneManager.SaveScene(scene);
    }

    private static Dictionary<string, UnityEngine.Object> References(UnityEngine.Object source, IEnumerable<string> names)
    {
        var data = new Dictionary<string, UnityEngine.Object>();
        var serialized = new SerializedObject(source);
        foreach (var name in names)
        {
            var property = serialized.FindProperty(name);
            if (property == null) throw new InvalidOperationException(source.GetType().Name + "." + name + " is missing.");
            data[name] = property.objectReferenceValue;
        }
        return data;
    }

    private static void Assign(UnityEngine.Object target, Dictionary<string, UnityEngine.Object> data)
    {
        var serialized = new SerializedObject(target);
        foreach (var entry in data)
        {
            var property = serialized.FindProperty(entry.Key);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + "." + entry.Key + " is missing.");
            property.objectReferenceValue = entry.Value;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void RemoveFusion(GameObject root)
    {
        foreach (var component in root.GetComponentsInChildren<Component>(true).Reverse())
        {
            if (component == null) continue;
            var space = component.GetType().Namespace;
            if (space != null && space.StartsWith("Fusion", StringComparison.Ordinal))
                UnityEngine.Object.DestroyImmediate(component, true);
        }
    }

    private static void AddBuildScene(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.All(s => s.path != path)) scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
