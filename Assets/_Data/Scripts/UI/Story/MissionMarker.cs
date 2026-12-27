using UnityEngine;

/// <summary>
/// Dấu chỉ mục tiêu ngay trong cảnh: vòng sáng dưới đất và mũi tên vàng nhấp nhô phía trên.
/// </summary>
public class MissionMarker : StandMonoBehaviour
{
    [SerializeField] protected Transform _Arrow;
    [SerializeField] protected SpriteRenderer _Ring;
    [Tooltip("Mũi tên cao hơn mặt đất bao nhiêu: trên đầu người và trên món đồ")]
    [SerializeField] protected float _HeightNpc = 2.9f;
    [SerializeField] protected float _HeightItem = 1.9f;

    private Vector3 _RingScale = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        if (this._Ring != null) this._RingScale = this._Ring.transform.localScale;
        this.SetVisible(false);
    }

    protected virtual void LateUpdate()
    {
        IObjectiveSource source = Objective.Current;
        bool isShow = source != null && source.TryGetTarget(out Vector2 _) && !UILoadingScreen.IsLoading;

        this.SetVisible(isShow);
        if (!isShow) return;

        source.TryGetTarget(out Vector2 target);
        this.transform.position = target;

        float wave = Mathf.Sin(Time.time * 4.5f);
        float height = source is MissionManager mission
            ? mission.Phase == MissionPhase.Steal ? this._HeightItem : this._HeightNpc
            : source.MarkerHeight;

        this._Arrow.localPosition = new Vector3(0f, height + .22f * wave, 0f);
        this._Ring.transform.localScale = this._RingScale * (1f + .07f * wave);
    }

    protected virtual void SetVisible(bool isShow)
    {
        if (this._Arrow.gameObject.activeSelf == isShow) return;

        this._Arrow.gameObject.SetActive(isShow);
        this._Ring.gameObject.SetActive(isShow);
    }
}
