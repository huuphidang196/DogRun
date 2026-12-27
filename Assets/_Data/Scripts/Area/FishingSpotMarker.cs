using UnityEngine;

/// <summary>
/// Vòng vàng và mũi tên ở đúng chỗ đứng câu cá. Lại gần bến thì hiện, bước vào vòng thì ẩn đi cho khỏi vướng mắt.
/// </summary>
public class FishingSpotMarker : StandMonoBehaviour
{
    [SerializeField] protected SpriteRenderer _Ring;
    [SerializeField] protected SpriteRenderer _Arrow;
    [SerializeField] protected float _ShowDistance = 24f;
    [SerializeField] protected float _ArrowHeight = 2.3f;

    private Vector3 _RingScale;
    private float _Alpha;

    protected override void Awake()
    {
        base.Awake();
        this._RingScale = this._Ring.transform.localScale;
        this.Apply();
    }

    protected virtual void Update()
    {
        this._Alpha = Mathf.MoveTowards(this._Alpha, this.IsShow() ? 1f : 0f, Time.deltaTime * 3f);
        this.Apply();
    }

    protected virtual bool IsShow()
    {
        if (PlayerCtrl.Instance == null || AreaManager.Instance == null) return false;
        if (AreaManager.Instance.LakeFishingManager.CheckPlayerInPlotFishingArea()) return false;

        Vector2 toPlayer = PlayerCtrl.Instance.transform.position - this.transform.position;
        return toPlayer.sqrMagnitude <= this._ShowDistance * this._ShowDistance;
    }

    protected virtual void Apply()
    {
        float wave = Mathf.Sin(Time.time * 4f);

        this._Ring.enabled = this._Arrow.enabled = this._Alpha > 0f;
        if (this._Alpha <= 0f) return;

        this._Ring.color = this._Arrow.color = new Color(1f, 1f, 1f, this._Alpha);
        this._Ring.transform.localScale = this._RingScale * (1f + .06f * wave);
        this._Arrow.transform.localPosition = new Vector3(0f, this._ArrowHeight + .2f * wave, 0f);
    }
}
