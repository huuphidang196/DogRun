using UnityEngine;

/// <summary>Đang câu bằng mồi siêu đỉnh thì phao phát sáng nhấp nháy.</summary>
public class BaitGlow : StandMonoBehaviour
{
    [SerializeField] protected SpriteRenderer _Renderer;
    [SerializeField, Range(0f, 1f)] protected float _Alpha = .75f;

    private Vector3 _Scale;

    protected override void Awake()
    {
        base.Awake();
        this._Scale = this._Renderer.transform.localScale;
        this._Renderer.enabled = false;
    }

    protected virtual void Update()
    {
        LakeFishingManager lake = AreaManager.Instance != null ? AreaManager.Instance.LakeFishingManager : null;
        bool isShow = lake != null && lake.IsGame && lake.IsAutoFishing && Life.Data.BaitCasts > 0 &&
                      (lake.Phase == FishPhase.Waiting || lake.Phase == FishPhase.Nibble || lake.Phase == FishPhase.Bite);

        if (this._Renderer.enabled != isShow) this._Renderer.enabled = isShow;
        if (!isShow) return;

        float wave = .5f + .5f * Mathf.Sin(Time.time * 4.5f);
        Color color = this._Renderer.color;
        color.a = this._Alpha * (.55f + .45f * wave);
        this._Renderer.color = color;
        this._Renderer.transform.localScale = this._Scale * (.9f + .2f * wave);
    }
}
