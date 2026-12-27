using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Nhân vật chỉ xuất hiện ở một đoạn của cốt truyện (ông Bảy và cô y tá ra sân ở đoạn kết).
/// </summary>
public class MissionActor : StandMonoBehaviour
{
    [SerializeField] protected List<GameObject> _Actors = new List<GameObject>();
    [SerializeField] protected MissionPhase _FromPhase = MissionPhase.Finale;

    protected override void OnEnable()
    {
        base.OnEnable();
        MissionManager.OnChanged += this.Refresh;
        this.Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        MissionManager.OnChanged -= this.Refresh;
    }

    protected virtual void Refresh()
    {
        MissionManager mission = MissionManager.Instance;
        bool isShow = mission != null && mission.IsRunning && mission.Phase >= this._FromPhase;

        foreach (GameObject actor in this._Actors)
            if (actor != null) actor.SetActive(isShow);
    }
}
