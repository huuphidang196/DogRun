// Đưa Player và các chú chó (đang active trong scene) vào khu sân dành sẵn trong làng mới:
// chó về chỗ cũ trong sân chó (Dog_Yard, quanh 29..36, 26..31), player đứng trên đường cạnh sân. Có thể Ctrl+Z.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VillageV3PlaceActors
{
    private static readonly Vector2 PlayerPos = new Vector2(19.1f, 30f);   // on the road beside the dog yard
    private static readonly Dictionary<string, Vector2> DogPos = new Dictionary<string, Vector2>
    {
        { "Dog_Leader",   new Vector2(29.00f, 26.20f) },
        { "Dog_Clever",   new Vector2(29.05f, 29.18f) },
        { "Dog_Listener", new Vector2(31.58f, 27.96f) },
        { "Dog_Sleeper",  new Vector2(32.46f, 30.97f) },
        { "Dog_Tracker",  new Vector2(33.61f, 25.79f) },
        { "Dog_Alarm",    new Vector2(34.84f, 28.54f) },
        { "Dog_Patrol",   new Vector2(36.07f, 30.50f) },
    };

    [MenuItem("Tools/Village V3/Place Player And Dogs In Village")]
    public static void Place()
    {
        var sb = new StringBuilder("[Village V3] Đặt nhân vật: ");
        int moved = 0;
        foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(false))
        {
            if (mb == null) continue;
            string t = mb.GetType().Name;
            Vector2 target;
            if (t == "PlayerCtrl") target = PlayerPos;
            else if (t == "DogObjCtrl" && DogPos.TryGetValue(StripClone(mb.name), out target)) { }
            else continue;
            var tr = mb.transform;
            Undo.RecordObject(tr, "Place actors");
            tr.position = new Vector3(target.x, target.y, tr.position.z);
            sb.Append(mb.name).Append("→").Append(target).Append("  ");
            moved++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log(sb.Append("(").Append(moved).Append(" đối tượng)").ToString());
    }

    private static string StripClone(string n)
    {
        int i = n.IndexOf('(');
        return (i > 0 ? n.Substring(0, i) : n).Trim();
    }
}
#endif
