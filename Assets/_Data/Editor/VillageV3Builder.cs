// Builds the V3 village scenery (Sprites/3.Village_Asset_03) in Scene_AI.
// Menu: Tools > Village V3 > Build In Scene_AI   (re-running replaces the old build)
//       Tools > Village V3 > Remove From Scene_AI
// Generated layout: 24 x 16 cells of 2.56 units, matching Camera_Follow bounds (-31..31, -24..18).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VillageV3Builder
{
    private const string ROOT_NAME = "AI_Village_V3";
    private const string SCENE_NAME = "Scene_AI";
    private const string SPRITE_ROOT = "Assets/_Data/Sprites/3.Village_Asset_03/";

    // Existing layers in this project: trees use this one, dogs use "Layer 3".
    private const int TREE_LAYER_ID = -44025399;

    [MenuItem("Tools/Village V3/Build In Scene_AI")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != SCENE_NAME)
        {
            EditorUtility.DisplayDialog("Village V3", "Hãy mở scene " + SCENE_NAME + " trước khi build.", "OK");
            return;
        }

        Remove();

        int groundLayerId = LowestSortingLayerId();
        int uprightLayerId = SortingLayerExists(TREE_LAYER_ID) ? TREE_LAYER_ID : groundLayerId;

        var root = new GameObject(ROOT_NAME);
        Undo.RegisterCreatedObjectUndo(root, "Build Village V3");
        var groups = new Dictionary<string, Transform>();
        var cache = new Dictionary<string, Sprite>();
        int created = 0, missing = 0;

        foreach (string raw in DATA.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            string[] f = line.Split('|');

            string group = f[0], name = f[1], path = SPRITE_ROOT + f[2];
            if (!cache.TryGetValue(path, out Sprite sprite))
            {
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                cache[path] = sprite;
            }
            if (sprite == null) { missing++; Debug.LogWarning("[Village V3] Không tìm thấy sprite: " + path); continue; }

            if (!groups.TryGetValue(group, out Transform parent))
            {
                parent = new GameObject(group).transform;
                parent.SetParent(root.transform, false);
                groups[group] = parent;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(F(f[3]), F(f[4]), 0f);
            go.transform.localScale = new Vector3(F(f[5]), F(f[6]), 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerID = f[8] == "1" ? uprightLayerId : groundLayerId;
            sr.sortingOrder = int.Parse(f[7], CultureInfo.InvariantCulture);
            sr.color = new Color(F(f[9]), F(f[10]), F(f[11]), F(f[12]));
            created++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("[Village V3] Đã tạo " + created + " object (thiếu sprite: " + missing + "). Ground layer: "
                  + SortingLayer.IDToName(groundLayerId) + ", upright layer: " + SortingLayer.IDToName(uprightLayerId));
    }

    [MenuItem("Tools/Village V3/Remove From Scene_AI")]
    public static void Remove()
    {
        var old = GameObject.Find(ROOT_NAME);
        while (old != null)
        {
            Undo.DestroyObjectImmediate(old);
            old = GameObject.Find(ROOT_NAME);
        }
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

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

    // group|name|sprite path|x|y|scaleX|scaleY|order|upright(1/0)|r|g|b|a
    private const string DATA = @"
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-32.0|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-32.0|16.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_B|V3_03_Rice_Paddy_sprites/Paddy_Green_B.png|-32.0|13.64|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|11.08|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|8.52|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-32.0|5.96|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|3.4|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_B|V3_03_Rice_Paddy_sprites/Paddy_Green_B.png|-32.0|0.84|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|-1.72|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-32.0|-4.28|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|-6.84|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|-9.4|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|-11.96|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-32.0|-14.52|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_B|V3_03_Rice_Paddy_sprites/Paddy_Green_B.png|-32.0|-17.08|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_B|V3_03_Rice_Paddy_sprites/Paddy_Green_B.png|-32.0|-19.64|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-32.0|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-32.0|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-29.44|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-29.44|16.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|13.64|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|11.08|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_B|V3_03_Rice_Paddy_sprites/Paddy_Green_B.png|-29.44|8.52|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-29.44|5.96|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|3.4|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|0.84|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|-1.72|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-29.44|-4.28|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|-6.84|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_B|V3_03_Rice_Paddy_sprites/Paddy_Green_B.png|-29.44|-9.4|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|-11.96|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-29.44|-14.52|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|-17.08|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|-19.64|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-29.44|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_Dyke_Top|V3_03_Rice_Paddy_sprites/Paddy_Green_Dyke_Top.png|-29.44|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-26.88|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-26.88|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-26.88|11.08|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|8.52|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-26.88|5.96|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|3.4|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-26.88|0.84|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|-26.88|-1.72|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|-4.28|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|-6.84|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-26.88|-9.4|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-26.88|-11.96|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|-26.88|-14.52|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|-17.08|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-26.88|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-26.88|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-26.88|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-24.32|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-24.32|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-24.32|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-24.32|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-24.32|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-24.32|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-24.32|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-21.76|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-21.76|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|-21.76|13.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-21.76|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-21.76|-19.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-21.76|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-21.76|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-19.2|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-19.2|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-19.2|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-19.2|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-19.2|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-19.2|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-19.2|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-16.64|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-16.64|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-16.64|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-16.64|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-16.64|-19.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-16.64|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-16.64|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-14.08|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-14.08|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|-14.08|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-14.08|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|-14.08|-19.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-14.08|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-14.08|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-11.52|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-11.52|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|-11.52|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-11.52|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|-11.52|-19.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-11.52|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-11.52|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-8.96|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-8.96|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-8.96|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-8.96|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|-8.96|-19.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-8.96|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|-8.96|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-6.4|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-6.4|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|-6.4|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-6.4|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-6.4|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-6.4|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-6.4|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-3.84|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-3.84|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|-3.84|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-3.84|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-3.84|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Green_A|V3_03_Rice_Paddy_sprites/Paddy_Green_A.png|-3.84|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-3.84|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|-1.28|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|-1.28|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-1.28|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|-1.28|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|-1.28|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Field_Path|V3_03_Rice_Paddy_sprites/Paddy_Field_Path.png|-1.28|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Field_Path|V3_03_Rice_Paddy_sprites/Paddy_Field_Path.png|-1.28|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|1.28|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|1.28|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|1.28|13.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|1.28|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|1.28|-19.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|1.28|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|1.28|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|3.84|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|3.84|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|3.84|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|3.84|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|3.84|-19.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Stubble|V3_03_Rice_Paddy_sprites/Paddy_Stubble.png|3.84|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Stubble|V3_03_Rice_Paddy_sprites/Paddy_Stubble.png|3.84|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|6.4|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|6.4|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|6.4|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|6.4|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|6.4|-19.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Stubble|V3_03_Rice_Paddy_sprites/Paddy_Stubble.png|6.4|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Stubble|V3_03_Rice_Paddy_sprites/Paddy_Stubble.png|6.4|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|8.96|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|8.96|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|8.96|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|8.96|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|8.96|-19.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Stubble|V3_03_Rice_Paddy_sprites/Paddy_Stubble.png|8.96|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Stubble|V3_03_Rice_Paddy_sprites/Paddy_Stubble.png|8.96|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|11.52|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|11.52|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|11.52|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|11.52|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|11.52|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|11.52|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|11.52|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|14.08|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|14.08|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|14.08|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|14.08|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|14.08|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|14.08|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|14.08|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|16.64|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_A|V3_03_Rice_Paddy_sprites/Paddy_Golden_A.png|16.64|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|16.64|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|16.64|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|16.64|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|16.64|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|16.64|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|19.2|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|19.2|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|19.2|13.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|19.2|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|19.2|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|19.2|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|19.2|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|21.76|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_Dyke_Left|V3_03_Rice_Paddy_sprites/Paddy_Golden_Dyke_Left.png|21.76|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|21.76|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|21.76|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|21.76|-19.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|21.76|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|21.76|-24.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|24.32|18.76|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Golden_B|V3_03_Rice_Paddy_sprites/Paddy_Golden_B.png|24.32|16.2|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|24.32|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|11.08|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|8.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|5.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|3.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|0.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-1.72|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-4.28|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-6.84|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-9.4|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-11.96|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-14.52|1.02|1.02|-1000|0|1|1|1|1
Ground|Road_Plain|V3_01_Road_Tiles_sprites/Road_Plain.png|24.32|-17.08|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|24.32|-19.64|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|24.32|-22.2|1.02|1.02|-1000|0|1|1|1|1
Paddy|Paddy_Flooded_Seedlings|V3_03_Rice_Paddy_sprites/Paddy_Flooded_Seedlings.png|24.32|-24.76|1.02|1.02|-1000|0|1|1|1|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|26.88|18.76|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|16.2|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|26.88|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|26.88|11.08|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|8.52|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|26.88|5.96|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|26.88|3.4|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|0.84|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-1.72|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-4.28|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-6.84|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-9.4|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-11.96|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|26.88|-14.52|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-17.08|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|26.88|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|26.88|-22.2|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|26.88|-24.76|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|18.76|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|16.2|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|13.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|11.08|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|8.52|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|29.44|5.96|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|29.44|3.4|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|0.84|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|29.44|-1.72|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|29.44|-4.28|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|-6.84|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|29.44|-9.4|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|29.44|-11.96|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|29.44|-14.52|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|29.44|-17.08|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|29.44|-19.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|29.44|-22.2|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|29.44|-24.76|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|18.76|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|16.2|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|32.0|13.64|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_03|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_03.png|32.0|11.08|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|8.52|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|5.96|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|3.4|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|0.84|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|-1.72|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|-4.28|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_04|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_04.png|32.0|-6.84|1.2991|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|-9.4|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|-11.96|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|-14.52|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|-17.08|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|-19.64|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_02|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_02.png|32.0|-22.2|1.2863|1.3889|-1000|0|0.45|0.8|0.98|1
Water|17_Water_White_01|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_01.png|32.0|-24.76|1.2927|1.3889|-1000|0|0.45|0.8|0.98|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-26.88|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-26.88|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-26.88|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-26.88|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-24.32|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-24.32|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-24.32|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-24.32|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-21.76|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-21.76|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-21.76|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-21.76|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-19.2|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-19.2|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-19.2|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-19.2|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-16.64|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-16.64|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-16.64|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-16.64|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-14.08|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-14.08|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-14.08|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-14.08|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-11.52|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-11.52|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-11.52|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-11.52|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-8.96|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-8.96|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-8.96|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-8.96|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-6.4|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-6.4|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-6.4|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-6.4|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-3.84|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-3.84|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|-1.28|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|-1.28|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|1.28|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|1.28|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|3.84|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|3.84|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|3.84|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|3.84|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|6.4|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|6.4|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|6.4|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|6.4|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|8.96|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|8.96|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|8.96|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|8.96|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|11.52|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|11.52|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|11.52|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|11.52|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|14.08|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|14.08|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|14.08|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|14.08|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|16.64|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|16.64|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|16.64|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|16.64|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|19.2|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|19.2|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|19.2|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|19.2|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|21.76|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|21.76|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|21.76|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|21.76|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|24.32|15.193|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|24.32|12.167|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Top|V3_02_Canal_Banks_sprites/Bank_Top.png|24.32|-18.087|1.0762|1.0|-990|0|1|1|1|1
Banks|Bank_Bottom|V3_02_Canal_Banks_sprites/Bank_Bottom.png|24.32|-21.113|1.0807|1.0|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|11.08|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|11.08|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|8.52|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|8.52|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|5.96|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|5.96|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|3.4|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|3.4|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|0.84|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|0.84|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-1.72|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-1.72|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-4.28|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-4.28|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-6.84|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-6.84|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-9.4|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-9.4|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-11.96|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-11.96|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-14.52|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-14.52|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|-28.428|-17.08|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Right|V3_02_Canal_Banks_sprites/Bank_Right.png|-25.297|-17.08|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|18.76|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|16.2|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|11.08|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|8.52|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|5.96|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|3.4|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|0.84|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-1.72|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-4.28|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-6.84|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-9.4|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-11.96|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-14.52|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-17.08|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-22.2|1.0|1.1033|-990|0|1|1|1|1
Banks|Bank_Left|V3_02_Canal_Banks_sprites/Bank_Left.png|25.332|-24.76|1.0|1.1033|-990|0|1|1|1|1
Compounds|Farm_Plot_RightEntrance|V3_14_Farm_Gate_Mill_sprites/Farm_Plot_RightEntrance.png|-19.712|4.68|1.0|1.0|-850|0|1|1|1|1
Lots|Lot_Thatched_Farm|V3_08_House_Lots_A_sprites/Lot_Thatched_Farm.png|-13.44|7.24|0.9|0.9|-850|0|1|1|1|1
Lots|Lot_Kitchen_Annex|V3_09_House_Lots_B_sprites/Lot_Kitchen_Annex.png|-13.44|1.992|0.9|0.9|-850|0|1|1|1|1
Compounds|Communal_House_Compound|V3_12_Center_Landmarks_sprites/Communal_House_Compound.png|-1.28|4.68|1.0|1.0|-850|0|1|1|1|1
Compounds|DogYard_Compound|V3_11_Dog_Yard_sprites/DogYard_Compound.png|15.36|4.68|1.0|1.0|-850|0|1|1|1|1
Lots|Lot_Grocery_EmptyYard_Open|V3_10_House_Lots_C_sprites/Lot_Grocery_EmptyYard_Open.png|-19.712|-5.56|0.9|0.9|-850|0|1|1|1|1
Lots|Lot_TeaStall|V3_10_House_Lots_C_sprites/Lot_TeaStall.png|-13.44|-5.56|0.9|0.9|-850|0|1|1|1|1
Lots|Lot_2Storey_EmptyYard_Open|V3_08_House_Lots_A_sprites/Lot_2Storey_EmptyYard_Open.png|-19.712|-10.808|0.9|0.9|-850|0|1|1|1|1
Lots|Lot_Cottage_EmptyYard_Open|V3_09_House_Lots_B_sprites/Lot_Cottage_EmptyYard_Open.png|-13.44|-10.808|0.9|0.9|-850|0|1|1|1|1
Compounds|Banyan_Square|V3_12_Center_Landmarks_sprites/Banyan_Square.png|-1.792|-9.144|0.9|0.9|-850|0|1|1|1|1
Compounds|Lotus_Pond_NoWater|V3_13_Closed_Areas_Pond_sprites/Lotus_Pond_NoWater.png|3.456|-5.944|0.55|0.55|-850|0|1|1|1|1
Compounds|Football_Field_Closed|V3_13_Closed_Areas_Pond_sprites/Football_Field_Closed.png|11.008|-7.096|1.0|1.0|-850|0|1|1|1|1
Compounds|RiceDrying_Yard_Closed|V3_13_Closed_Areas_Pond_sprites/RiceDrying_Yard_Closed.png|18.944|-7.608|1.0|1.0|-850|0|1|1|1|1
Lots|Lot_Villa_FlowerYard|V3_09_House_Lots_B_sprites/Lot_Villa_FlowerYard.png|11.264|-13.368|0.9|0.9|-850|0|1|1|1|1
Lots|Lot_Ancestral_House|V3_10_House_Lots_C_sprites/Lot_Ancestral_House.png|18.944|-14.008|0.9|0.9|-850|0|1|1|1|1
Compounds|Village_Gate_Bridge|V3_14_Farm_Gate_Mill_sprites/Village_Gate_Bridge.png|-1.28|-19.256|1.0|1.0|-840|0|1|1|1|1
Compounds|Water_Mill_Canal|V3_14_Farm_Gate_Mill_sprites/Water_Mill_Canal.png|-26.752|0.584|0.8|0.8|-840|0|1|1|1|1
Compounds|Lotus_Pond_Water|00_Reused_From_V2/V2_17_Water_White_sprites/17_Water_White_13.png|3.456|-6.072|0.42|0.62|-851|0|0.45|0.8|0.98|1
Trees|08_Tree_A_04|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_04.png|-22.272|11.208|0.62|0.62|224|1|1|1|1|1
Trees|09_Tree_B_03|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_03.png|-17.152|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_02|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_02.png|-12.032|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_04|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_04.png|-6.4|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_01|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_01.png|4.096|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_05|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_05.png|9.216|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_04|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_04.png|14.336|11.208|0.62|0.62|224|1|1|1|1|1
Trees|09_Tree_B_04|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_04.png|19.456|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_01|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_01.png|23.808|11.208|0.62|0.62|224|1|1|1|1|1
Trees|08_Tree_A_03|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_03.png|-24.32|8.264|0.62|0.62|236|1|1|1|1|1
Trees|08_Tree_A_07|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_07.png|-24.32|-4.536|0.62|0.62|286|1|1|1|1|1
Trees|09_Tree_B_05|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_05.png|-24.32|-9.656|0.62|0.62|306|1|1|1|1|1
Trees|08_Tree_A_05|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_05.png|-24.32|-14.776|0.62|0.62|326|1|1|1|1|1
Trees|09_Tree_B_01|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_01.png|24.192|8.264|0.62|0.62|236|1|1|1|1|1
Trees|09_Tree_B_04|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_04.png|24.192|-1.976|0.62|0.62|276|1|1|1|1|1
Trees|09_Tree_B_04|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_04.png|24.192|-9.144|0.62|0.62|304|1|1|1|1|1
Trees|09_Tree_B_08|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_08.png|24.192|-14.776|0.62|0.62|326|1|1|1|1|1
Trees|08_Tree_A_04|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_04.png|-22.272|-16.952|0.62|0.62|334|1|1|1|1|1
Trees|08_Tree_A_04|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_04.png|-8.704|-16.952|0.62|0.62|334|1|1|1|1|1
Trees|09_Tree_B_08|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_08.png|6.144|-16.952|0.62|0.62|334|1|1|1|1|1
Trees|09_Tree_B_07|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_07.png|15.104|-16.952|0.62|0.62|334|1|1|1|1|1
Trees|09_Tree_B_08|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_08.png|23.04|-16.952|0.62|0.62|334|1|1|1|1|1
Trees|09_Tree_B_08|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_08.png|-8.96|-1.72|0.5|0.5|275|1|1|1|1|1
Trees|09_Tree_B_02|00_Reused_From_V2/V2_09_Tree_B_sprites/09_Tree_B_02.png|6.4|-1.72|0.5|0.5|275|1|1|1|1|1
Trees|08_Tree_A_03|00_Reused_From_V2/V2_08_Tree_A_sprites/08_Tree_A_03.png|6.4|9.032|0.5|0.5|233|1|1|1|1|1
Props|Flag_Vietnam|V3_16_Props_sprites/Flag_Vietnam.png|-4.352|-1.208|0.6|0.6|273|1|1|1|1|1
Props|Flag_Festival|V3_16_Props_sprites/Flag_Festival.png|1.792|-1.208|0.6|0.6|273|1|1|1|1|1
Props|Street_Lamp|V3_16_Props_sprites/Street_Lamp.png|-9.984|-0.824|0.6|0.6|271|1|1|1|1|1
Props|Street_Lamp|V3_16_Props_sprites/Street_Lamp.png|7.424|-0.824|0.6|0.6|271|1|1|1|1|1
Props|Street_Lamp|V3_16_Props_sprites/Street_Lamp.png|-9.984|-15.544|0.6|0.6|329|1|1|1|1|1
Props|Electric_Pole|V3_16_Props_sprites/Electric_Pole.png|7.424|-15.416|0.6|0.6|328|1|1|1|1|1
Props|Electric_Pole|V3_16_Props_sprites/Electric_Pole.png|-9.984|9.288|0.6|0.6|232|1|1|1|1|1
Props|Haystack|V3_16_Props_sprites/Haystack.png|-22.016|-1.592|0.6|0.6|274|1|1|1|1|1
Props|Hand_Cart|V3_16_Props_sprites/Hand_Cart.png|-21.504|-14.776|0.6|0.6|326|1|1|1|1|1
Props|Firewood|V3_16_Props_sprites/Firewood.png|-16.896|-14.904|0.6|0.6|326|1|1|1|1|1
Props|Clay_Jars|V3_16_Props_sprites/Clay_Jars.png|-12.288|-14.904|0.6|0.6|326|1|1|1|1|1
Props|Bicycle|V3_16_Props_sprites/Bicycle.png|-5.632|-14.776|0.6|0.6|326|1|1|1|1|1
Props|Potted_Plants|V3_16_Props_sprites/Potted_Plants.png|3.584|-14.648|0.6|0.6|325|1|1|1|1|1
Props|Hibiscus_Bush|V3_16_Props_sprites/Hibiscus_Bush.png|11.008|-1.592|0.6|0.6|274|1|1|1|1|1
Props|Hibiscus_Bush|V3_16_Props_sprites/Hibiscus_Bush.png|19.968|-1.592|0.6|0.6|274|1|1|1|1|1
Props|Lantern_String|V3_16_Props_sprites/Lantern_String.png|-1.792|-3.128|0.6|0.6|280|1|1|1|1|1
Props|Laundry_Line|V3_16_Props_sprites/Laundry_Line.png|-16.64|-1.72|0.6|0.6|275|1|1|1|1|1
Props|Bougainvillea_Arch|V3_16_Props_sprites/Bougainvillea_Arch.png|-1.28|-15.16|0.55|0.55|327|1|1|1|1|1
Props|Bench|V3_16_Props_sprites/Bench.png|3.584|-11.192|0.5|0.5|312|1|1|1|1|1
Props|Incense_Urn|V3_16_Props_sprites/Incense_Urn.png|-6.912|-1.464|0.5|0.5|274|1|1|1|1|1
WaterDeco|LilyPads_Lotus|V3_02_Canal_Banks_sprites/LilyPads_Lotus.png|-21.76|13.64|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Lotus|V3_02_Canal_Banks_sprites/LilyPads_Lotus.png|-11.52|13.64|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Small|V3_02_Canal_Banks_sprites/LilyPads_Small.png|8.96|13.64|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Small|V3_02_Canal_Banks_sprites/LilyPads_Small.png|19.2|13.64|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Small|V3_02_Canal_Banks_sprites/LilyPads_Small.png|-19.2|-19.64|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Lotus|V3_02_Canal_Banks_sprites/LilyPads_Lotus.png|14.08|-19.64|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Lotus|V3_02_Canal_Banks_sprites/LilyPads_Lotus.png|-26.88|-6.84|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Lotus|V3_02_Canal_Banks_sprites/LilyPads_Lotus.png|-26.88|-14.52|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Small|V3_02_Canal_Banks_sprites/LilyPads_Small.png|29.44|-4.28|0.6|0.6|-980|0|1|1|1|1
WaterDeco|LilyPads_Lotus|V3_02_Canal_Banks_sprites/LilyPads_Lotus.png|29.44|-17.08|0.6|0.6|-980|0|1|1|1|1
WaterDeco|Reed_Clump|V3_02_Canal_Banks_sprites/Reed_Clump.png|-16.64|14.152|0.5|0.5|213|1|1|1|1|1
WaterDeco|Reed_Clump|V3_02_Canal_Banks_sprites/Reed_Clump.png|3.84|14.152|0.5|0.5|213|1|1|1|1|1
WaterDeco|Reed_Clump|V3_02_Canal_Banks_sprites/Reed_Clump.png|-8.96|-19.128|0.5|0.5|343|1|1|1|1|1
WaterDeco|Reed_Clump|V3_02_Canal_Banks_sprites/Reed_Clump.png|-26.88|6.472|0.5|0.5|243|1|1|1|1|1
WaterDeco|RiverBank_Reeds_V|V3_02_Canal_Banks_sprites/RiverBank_Reeds_V.png|24.96|16.2|0.7|0.7|205|1|1|1|1|1
WaterDeco|RiverBank_Reeds_V|V3_02_Canal_Banks_sprites/RiverBank_Reeds_V.png|24.96|5.96|0.7|0.7|245|1|1|1|1|1
WaterDeco|RiverBank_Reeds_V|V3_02_Canal_Banks_sprites/RiverBank_Reeds_V.png|24.96|-6.84|0.7|0.7|295|1|1|1|1|1
WaterDeco|RiverBank_Reeds_V|V3_02_Canal_Banks_sprites/RiverBank_Reeds_V.png|24.96|-22.2|0.7|0.7|355|1|1|1|1|1
Villagers|NPC_Buffalo_Plow|V3_15_Characters_sprites/NPC_Buffalo_Plow.png|-17.92|-22.072|0.75|0.75|355|1|1|1|1|1
Villagers|NPC_Farmer_Transplant|V3_15_Characters_sprites/NPC_Farmer_Transplant.png|15.872|-22.2|0.6|0.6|356|1|1|1|1|1
Villagers|NPC_Farmer_Transplant|V3_15_Characters_sprites/NPC_Farmer_Transplant.png|20.48|-23.48|0.6|0.6|361|1|1|1|1|1
Villagers|NPC_Farmer_RakeRice|V3_15_Characters_sprites/NPC_Farmer_RakeRice.png|19.712|-9.144|0.55|0.55|305|1|1|1|1|1
Villagers|NPC_Farmer_Hoe|V3_15_Characters_sprites/NPC_Farmer_Hoe.png|-20.736|3.656|0.5|0.5|255|1|1|1|1|1
Villagers|NPC_Boy_Football|V3_15_Characters_sprites/NPC_Boy_Football.png|10.24|-7.864|0.5|0.5|300|1|1|1|1|1
Villagers|NPC_Girl_JumpRope|V3_15_Characters_sprites/NPC_Girl_JumpRope.png|2.048|-13.496|0.55|0.55|322|1|1|1|1|1
Villagers|NPC_Fisherman|V3_15_Characters_sprites/NPC_Fisherman.png|24.448|-12.216|0.6|0.6|317|1|1|1|1|1
Villagers|NPC_Rower_Boat|V3_15_Characters_sprites/NPC_Rower_Boat.png|28.928|5.704|0.75|0.75|247|1|1|1|1|1
Villagers|NPC_OldWoman_Broom|V3_15_Characters_sprites/NPC_OldWoman_Broom.png|-5.888|-1.848|0.6|0.6|276|1|1|1|1|1
Villagers|NPC_Woman_QuangGanh|V3_15_Characters_sprites/NPC_Woman_QuangGanh.png|-8.96|-8.632|0.6|0.6|303|1|1|1|1|1
Villagers|NPC_Woman_Basket|V3_15_Characters_sprites/NPC_Woman_Basket.png|6.4|3.144|0.6|0.6|257|1|1|1|1|1
Villagers|NPC_OldMan_BaGac|V3_15_Characters_sprites/NPC_OldMan_BaGac.png|6.528|-9.656|0.6|0.6|307|1|1|1|1|1
";
}
#endif
