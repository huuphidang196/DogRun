using UnityEngine;

/// <summary>Diều đứt dây: bay theo gió, chạy theo tới chỗ nó rơi.</summary>
public class LostKiteEvent : SurpriseEvent
{
    [SerializeField] protected Sprite _KiteSprite;
    [SerializeField] protected float _FlySpeed = 6.4f;
    [SerializeField] protected float _FlyDistance = 46f;

    private Transform _Kite;
    private Transform _View;
    private Vector2 _From;
    private Vector2 _To;
    private float _Progress;

    public override void Begin()
    {
        base.Begin();

        this._From = WorldProp.PlayerFoot + Random.insideUnitCircle.normalized * 4f;
        this._To = this._From;
        for (int i = 0; i < 24; i++)
        {
            Vector2 want = this._From + Random.insideUnitCircle.normalized * this._FlyDistance;
            if (!PathWalker.TryGetWalkable(want, 5f, out Vector2 point)) continue;
            this._To = point;
            break;
        }

        GameObject root = WorldProp.Root("Dieu_Dut_Day", this._From);
        SpriteRenderer view = WorldProp.AddSprite(root.transform, "Hinh", this._KiteSprite, WorldProp.UPRIGHT_LAYER, 63);
        view.transform.localScale = Vector3.one * (1.7f / this._KiteSprite.bounds.size.y);
        WorldProp.AddShadow(root.transform, new Vector2(1.3f, .4f));
        this._Kite = root.transform;
        this._View = view.transform;
        this._Progress = 0f;
        this.Keep(root);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        this._Progress = Mathf.Min(1f, this._Progress + deltaTime * this._FlySpeed / Mathf.Max(1f, Vector2.Distance(this._From, this._To)));
        Vector2 position = Vector2.Lerp(this._From, this._To, this._Progress) + new Vector2(Mathf.Sin(Time.time * 1.7f), 0f) * .7f * (1f - this._Progress);
        this._Kite.position = new Vector3(position.x, position.y, WorldProp.FOOT);

        float height = this._Progress >= 1f ? .7f : Mathf.Lerp(4.6f, .7f, Mathf.Pow(this._Progress, 3f)) + Mathf.Sin(Time.time * 2.3f) * .35f;
        this._View.localPosition = new Vector3(0f, height, 0f);
        this._View.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * 16f * (1f - this._Progress));

        if (this._Progress >= 1f && (position - WorldProp.PlayerFoot).sqrMagnitude < 2f) this.Win();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this._Kite != null ? (Vector2)this._Kite.position + Vector2.up * WorldProp.PLAYER_FEET : Vector2.zero;
        return this._Kite != null;
    }
}
