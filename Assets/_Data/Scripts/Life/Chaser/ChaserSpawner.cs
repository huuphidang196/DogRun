using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Thả con vật rượt đuổi ra làng và biết chỗ nào là nước, chỗ nào là cầu gỗ.
/// </summary>
public class ChaserSpawner : Singleton<ChaserSpawner>
{
    private const string CHASER_PATH = "SO/Life/Chaser";

    [Tooltip("Cầu gỗ: ngỗng không dám bước lên")]
    [SerializeField] protected List<Rect> _Bridges = new List<Rect>();
    [Tooltip("Mặt nước (ao, sông, bến): tới sát là ong bỏ đi")]
    [SerializeField] protected List<Rect> _Waters = new List<Rect>();

    private readonly Dictionary<string, ChaserSO> _Configs = new Dictionary<string, ChaserSO>();

    protected override void Awake()
    {
        base.Awake();
        foreach (ChaserSO config in Resources.LoadAll<ChaserSO>(CHASER_PATH)) this._Configs[config.Id] = config;
    }

    public static ChaserSO Find(string id)
    {
        if (Instance == null || string.IsNullOrEmpty(id)) return null;
        return Instance._Configs.TryGetValue(id, out ChaserSO config) ? config : null;
    }

    public static void Spawn(QuestGuard guard, List<Chaser> result)
    {
        ChaserSO config = Find(guard.Chaser);

        if (config == null)
        {
            Debug.LogWarning("ChaserSpawner: không có con vật " + guard.Chaser);
            return;
        }

        Vector2 center = guard.Position + Vector2.down * WorldProp.PLAYER_FEET;
        List<Chaser> flock = new List<Chaser>();
        int count = config.Kind == ChaserKind.Bee ? 1 : Mathf.Max(1, guard.Count);

        for (int i = 0; i < count; i++)
        {
            Vector2 want = center + (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / count) * Vector2.right) * Mathf.Min(1.6f, guard.Radius);
            if (!PathWalker.TryGetWalkable(want, 4f, out Vector2 foot)) foot = center;

            Chaser chaser = Chaser.Create(config, foot, guard.Radius);
            flock.Add(chaser);
            result.Add(chaser);
        }

        for (int i = 0; i < flock.Count; i++) flock[i].SetFlock(flock, i);
    }

    public static bool IsOnBridge(Vector2 position)
    {
        if (Instance == null) return false;
        foreach (Rect area in Instance._Bridges) if (area.Contains(position)) return true;
        return false;
    }

    public static bool IsNearWater(Vector2 position, float distance)
    {
        if (Instance == null) return false;
        foreach (Rect area in Instance._Waters) if (AreaSoundManager.GetDistance(area, position) <= distance) return true;
        return false;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.8f, .5f, .2f);
        foreach (Rect area in this._Bridges) Gizmos.DrawWireCube(area.center, area.size);
        Gizmos.color = new Color(.2f, .6f, 1f);
        foreach (Rect area in this._Waters) Gizmos.DrawWireCube(area.center, area.size);
    }
}
