// Dựng lại ngôi làng theo ảnh tham chiếu V3_00_Scene_Reference_v7.png bằng các sprite trong
// Sprites/3.Village_Asset_03 (ruộng lúa, kênh bao quanh, sông bên phải, đình, cây đa, chợ, bến thuyền...).
//
// Menu: Tools > Village V3 > Build Reference Village (current scene)
//       Tools > Village V3 > Remove Reference Village
//
// Bản v3: bám theo ảnh mẫu. Lưới đường bằng ô đường V3 (lòng đường đất 8.2 đơn vị >= 3 lần chó 2.56), mỗi ô giữa
// các đường là một lô nhà hoặc công trình; cửa nhà cao ~1.1 lần player. Tâm làng (cây đa) nằm đúng ở (0,0,0).
// Build cũng cập nhật giới hạn camera (CameraFollower) cho khớp bản đồ mới.
// Ô cỏ nền V3_90_Generated/Grass_Fill_V3.png được tạo thêm (cùng tông với cỏ của ô đường V3).
//
// Bố cục nằm trong VillageV3RefLayout.json (cùng thư mục). Mỗi dòng là một sprite với vị trí (world units),
// scale, sorting order. Build lại sẽ xoá bản cũ "Village_V3_Reference" rồi tạo mới; có thể Ctrl+Z.
// Khi build, object "AI_Village_V3" (bản dựng cũ) được tắt đi để không chồng lên; Remove sẽ bật lại.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VillageV3RefLayoutBuilder
{
    private const string ROOT_NAME = "Village_V3_Reference";
    private const string OLD_ROOT_NAME = "AI_Village_V3";
    private const string LAYOUT_PATH = "Assets/_Data/Editor/VillageV3RefLayout.json";
    private const string SPRITE_ROOT = "Assets/_Data/Sprites/3.Village_Asset_03/";

    // Sorting layer the project already uses for trees (same as VillageV3Builder). Flat ground goes to the lowest layer.
    private const int TREE_LAYER_ID = -44025399;

    [Serializable]
    private class Item
    {
        public string g;   // group path, e.g. "Village/Houses"
        public string n;   // object name
        public string s;   // sprite path relative to SPRITE_ROOT
        public float w, h; // source image size in pixels (layout assumes 100 pixels per unit)
        public float x, y; // world position of the sprite's visual centre
        public float sx, sy;
        public int o;      // sorting order
        public float r, gr, b, a;
        public bool fx;    // flipX
        public bool u;     // upright object (tree, house, prop, character) -> tree sorting layer
    }

    [Serializable]
    private class Layout
    {
        public int version;
        public float unitsPerRefPx;
        public float camMinX, camMaxX, camMinY, camMaxY;   // giới hạn camera theo bản đồ (world units)
        public Item[] items;
    }

    [MenuItem("Tools/Village V3/Build Reference Village (current scene)")]
    public static void Build()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(LAYOUT_PATH);
        if (asset == null)
        {
            EditorUtility.DisplayDialog("Village V3", "Không tìm thấy file layout:\n" + LAYOUT_PATH, "OK");
            return;
        }
        var layout = JsonUtility.FromJson<Layout>(asset.text);
        if (layout == null || layout.items == null || layout.items.Length == 0)
        {
            EditorUtility.DisplayDialog("Village V3", "File layout rỗng hoặc sai định dạng.", "OK");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        RemoveRoot();

        // The previous generated village (AI_Village_V3) sits where the game camera looks; build in the same
        // place, borrow its sprite material, then hide it so the two do not overlap.
        var oldRoot = FindSceneRoot(OLD_ROOT_NAME);
        Material material = FindSceneSpriteMaterial(oldRoot);
        if (oldRoot != null && oldRoot.activeSelf)
        {
            Undo.RecordObject(oldRoot, "Hide old village");
            oldRoot.SetActive(false);
        }

        int groundLayerId = LowestSortingLayerId();
        int uprightLayerId = SortingLayerExists(TREE_LAYER_ID) ? TREE_LAYER_ID : groundLayerId;

        // Tâm làng = (0,0,0): dựng toả ra xung quanh gốc toạ độ.
        var root = new GameObject(ROOT_NAME);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        var groups = new Dictionary<string, Transform>();
        var cache = new Dictionary<string, Sprite>();
        int created = 0, missing = 0;

        try
        {
            for (int i = 0; i < layout.items.Length; i++)
            {
                var it = layout.items[i];
                if ((i & 127) == 0)
                    EditorUtility.DisplayProgressBar("Village V3", "Đang dựng làng... " + i + "/" + layout.items.Length,
                        (float)i / layout.items.Length);

                Sprite sprite = LoadSprite(SPRITE_ROOT + it.s, cache);
                if (sprite == null) { missing++; continue; }

                // The layout assumes 100 px per unit; sprites in this folder use other PPUs (30, 60, 100...),
                // so convert to the sprite's real size in units first.
                Rect rect = sprite.rect;
                float ppu = sprite.pixelsPerUnit;
                float unitW = rect.width / ppu, unitH = rect.height / ppu;
                float sx = it.sx * (it.w > 0 ? it.w / 100f / unitW : 1f);
                float sy = it.sy * (it.h > 0 ? it.h / 100f / unitH : 1f);

                var go = new GameObject(it.n);
                go.transform.SetParent(GetGroup(root.transform, it.g, groups), false);
                go.transform.localScale = new Vector3(sx, sy, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                if (material != null) sr.sharedMaterial = material;
                sr.flipX = it.fx;
                sr.color = new Color(it.r, it.gr, it.b, it.a);
                sr.sortingLayerID = it.u ? uprightLayerId : groundLayerId;
                sr.sortingOrder = it.o;

                // Place the centre of the sprite rect on (x, y) whatever its pivot is.
                float cx = (rect.width * 0.5f - sprite.pivot.x) / ppu;
                float cy = (rect.height * 0.5f - sprite.pivot.y) / ppu;
                if (it.fx) cx = -cx;
                go.transform.localPosition = new Vector3(it.x - cx * sx, it.y - cy * sy, 0f);
                created++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Undo.RegisterCreatedObjectUndo(root, "Build Reference Village");
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;

        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.in2DMode = true;
            view.Frame(new Bounds(Vector3.zero, new Vector3(70f, 50f, 1f)), false);
        }

        bool camOk = layout.camMaxX > layout.camMinX && layout.camMaxY > layout.camMinY &&
                     SetCameraBounds(layout.camMinX, layout.camMaxX, layout.camMinY, layout.camMaxY);

        Debug.Log("[Village V3] Đã dựng " + created + " sprite trong \"" + ROOT_NAME + "\" (thiếu sprite: " + missing +
                  ") tại " + root.transform.position + ", camera bounds: " + (camOk ? "đã cập nhật" : "KHÔNG tìm thấy CameraFollower") + ", material: " + (material != null ? material.name : "mặc định") +
                  ", ground layer: " + SortingLayer.IDToName(groundLayerId) + ", upright layer: " +
                  SortingLayer.IDToName(uprightLayerId));
    }

    [MenuItem("Tools/Village V3/Remove Reference Village")]
    public static void Remove()
    {
        RemoveRoot();
        SetCameraBounds(-31f, 31f, -24f, 18f);   // giá trị mặc định ban đầu của CameraFollower
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name != OLD_ROOT_NAME || go.transform.parent != null || go.activeSelf) continue;
            if (!go.scene.IsValid() || EditorUtility.IsPersistent(go)) continue;
            Undo.RecordObject(go, "Show old village");
            go.SetActive(true);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // CameraFollower clamps the camera to minX..maxX / minY..maxY; widen it to the new map.
    private static bool SetCameraBounds(float minX, float maxX, float minY, float maxY)
    {
        bool done = false;
        foreach (var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            if (mb == null || mb.GetType().Name != "CameraFollower") continue;
            var so = new SerializedObject(mb);
            var pMinX = so.FindProperty("minX"); var pMaxX = so.FindProperty("maxX");
            var pMinY = so.FindProperty("minY"); var pMaxY = so.FindProperty("maxY");
            if (pMinX == null || pMaxX == null || pMinY == null || pMaxY == null) continue;
            pMinX.floatValue = minX; pMaxX.floatValue = maxX; pMinY.floatValue = minY; pMaxY.floatValue = maxY;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(mb);
            done = true;
        }
        return done;
    }

    // Finds a root GameObject of the active scene by name, active or not.
    private static GameObject FindSceneRoot(string name)
    {
        foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    // Material used by the scene's existing sprites (e.g. Sprite-Unlit-Default), so the new village renders the same.
    private static Material FindSceneSpriteMaterial(GameObject preferred)
    {
        if (preferred != null)
        {
            var sr = preferred.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sharedMaterial != null) return sr.sharedMaterial;
        }
        foreach (var sr in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr.transform.root.name == ROOT_NAME || sr.sharedMaterial == null) continue;
            return sr.sharedMaterial;
        }
        return null;
    }

    private static void RemoveRoot()
    {
        var old = GameObject.Find(ROOT_NAME);
        while (old != null)
        {
            Undo.DestroyObjectImmediate(old);
            old = GameObject.Find(ROOT_NAME);
        }
    }

    private static Transform GetGroup(Transform root, string path, Dictionary<string, Transform> groups)
    {
        if (string.IsNullOrEmpty(path)) return root;
        if (groups.TryGetValue(path, out var t)) return t;
        int slash = path.LastIndexOf('/');
        Transform parent = slash < 0 ? root : GetGroup(root, path.Substring(0, slash), groups);
        t = new GameObject(slash < 0 ? path : path.Substring(slash + 1)).transform;
        t.SetParent(parent, false);
        groups[path] = t;
        return t;
    }

    private static Sprite LoadSprite(string path, Dictionary<string, Sprite> cache)
    {
        if (cache.TryGetValue(path, out var sprite)) return sprite;
        if (path.Contains("/V3_90_Generated/")) EnsureSpriteImport(path);
        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite s) { sprite = s; break; }
        }
        if (sprite == null) Debug.LogWarning("[Village V3] Không tìm thấy sprite: " + path);
        cache[path] = sprite;
        return sprite;
    }

    // Generated textures must be imported as single sprites (100 px per unit, no compression, clamp).
    private static void EnsureSpriteImport(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single &&
            Mathf.Approximately(ti.spritePixelsPerUnit, 100f) && ti.textureCompression == TextureImporterCompression.Uncompressed)
            return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }

    private static int LowestSortingLayerId()
    {
        SortingLayer best = SortingLayer.layers[0];
        foreach (var l in SortingLayer.layers)
            if (l.value < best.value) best = l;
        return best.id;
    }

    private static bool SortingLayerExists(int id)
    {
        foreach (var l in SortingLayer.layers)
            if (l.id == id) return true;
        return false;
    }
}
#endif
