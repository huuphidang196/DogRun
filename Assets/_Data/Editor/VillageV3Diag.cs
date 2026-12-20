#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

public static class VillageV3Diag
{
    [MenuItem("Tools/Village V3/Diag Log (tam thoi)")]
    public static void Log()
    {
        var sb = new StringBuilder("[V3Diag] playing=" + EditorApplication.isPlaying + " t=" + Time.time + "\n");
        var cam = Camera.main;
        if (cam != null) sb.AppendLine("MainCamera pos=" + cam.transform.position + " size=" + cam.orthographicSize + " aspect=" + cam.aspect);
        foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n == "CameraFollower")
            {
                var so = new SerializedObject(mb);
                sb.AppendLine("CameraFollower on " + mb.name + " pos=" + mb.transform.position + " bounds x[" +
                              so.FindProperty("minX").floatValue + "," + so.FindProperty("maxX").floatValue + "] y[" +
                              so.FindProperty("minY").floatValue + "," + so.FindProperty("maxY").floatValue + "]");
            }
            if (n == "PlayerCtrl") sb.AppendLine("Player " + mb.name + " pos=" + mb.transform.position + " active=" + mb.gameObject.activeInHierarchy);
            if (n == "DogObjCtrl") sb.AppendLine("Dog " + mb.name + " pos=" + mb.transform.position + " active=" + mb.gameObject.activeInHierarchy);
        }
        var root = GameObject.Find("Village_V3_Reference");
        sb.AppendLine("Village_V3_Reference pos=" + (root != null ? root.transform.position.ToString() : "null") +
                      " children=" + (root != null ? root.GetComponentsInChildren<SpriteRenderer>(true).Length : 0));
        Debug.Log(sb.ToString());
    }
}
#endif
