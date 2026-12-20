// Lưới A* cho làng: chép cấu hình PathFinder từ SampleScene, đổi kích thước cho vừa làng và quét thêm layer Water.
#if UNITY_EDITOR
using Pathfinding;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VillageNatural
{
    [MenuItem("Tools/Village Natural/10. Setup A* Grid")]
    public static void SetupPathfinding()
    {
        var scene = SceneManager.GetActiveScene(); AstarPath a = null; foreach (var r in scene.GetRootGameObjects()) { var f = r.GetComponentInChildren<AstarPath>(true); if (f != null) a = f; }
        if (a == null)
        {
            // mở tạm SampleScene dạng xem trước (không đổi gì ở đó) để lấy đúng cấu hình đang dùng
            var open = typeof(EditorSceneManager).GetMethod("OpenPreviewScene", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, new[] { typeof(string) }, null);
            var pre = (Scene)open.Invoke(null, new object[] { "Assets/_Data/Scenes/SampleScene.unity" });
            try
            {
                foreach (var r in pre.GetRootGameObjects())
                {
                    var f = r.GetComponentInChildren<AstarPath>(true); if (f == null) continue;
                    var go = new GameObject("PathFinder"); SceneManager.MoveGameObjectToScene(go, scene); var parent = GameObject.Find("InputManagerInstance"); if (parent != null) go.transform.SetParent(parent.transform, false);
                    a = go.AddComponent<AstarPath>(); EditorUtility.CopySerialized(f, a); break;
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(pre); }
        }
        if (a == null) { Debug.LogError("[Village Natural] Không tìm thấy PathFinder trong SampleScene"); return; }

        AstarPath.active = a; a.data.Awake(); a.data.DeserializeGraphs(); var g = a.data.gridGraph; if (g == null) g = a.data.AddGraph(typeof(GridGraph)) as GridGraph;
        // đủ phủ phần làng đi được (trong vòng kênh + dải đất bờ tây), không phủ ruộng và sông để quét nhanh
        Vector2 lo = new Vector2(-114, -54), hi = new Vector2(79, 78); g.center = new Vector3((lo.x + hi.x) * .5f, (lo.y + hi.y) * .5f, 0); g.SetDimensions(Mathf.RoundToInt(hi.x - lo.x), Mathf.RoundToInt(hi.y - lo.y), 1);
        g.collision.mask = LayerMask.GetMask("Obstacle", "Environment", "Water");
        a.Scan(); int ok = 0, all = 0; g.GetNodes(n => { all++; if (n.Walkable) ok++; }); a.data.SetData(a.data.SerializeGraphs()); EditorUtility.SetDirty(a); EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Village Natural] Lưới A*: " + g.width + "x" + g.depth + ", đi được " + ok + "/" + all + " ô, mask " + g.collision.mask.value);
    }
}
#endif
