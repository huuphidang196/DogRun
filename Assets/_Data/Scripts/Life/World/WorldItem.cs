using UnityEngine;

/// <summary>
/// Món đồ nằm dưới đất chờ nhặt: nhún nhẹ, có quầng sáng. Nhặt rồi thì bay vút lên và nhỏ dần.
/// </summary>
public class WorldItem : MonoBehaviour
{
    private const float BOB_SPEED = 3.2f;
    private const float TAKE_TIME = .35f;

    private SpriteRenderer _Renderer;
    private SpriteRenderer _Glow;
    private Vector3 _Home;
    private Vector3 _Scale;
    private Vector3 _GlowScale;
    private float _BobHeight = .14f;
    private float _Time;
    private float _TakeTimer = -1f;

    public bool IsTaken => this._TakeTimer >= 0f;
    public Vector2 Foot => this.transform.position;
    public SpriteRenderer Renderer => this._Renderer;

    public static WorldItem Create(Sprite sprite, Vector2 foot, float height, bool isBob = true, string name = "Mon_Do")
    {
        SpriteRenderer renderer = WorldProp.Upright(name, sprite, foot, height, false);
        WorldItem item = renderer.transform.parent.gameObject.AddComponent<WorldItem>();
        item._Renderer = renderer;
        item._Home = renderer.transform.localPosition;
        item._Scale = renderer.transform.localScale;
        item._BobHeight = isBob ? .14f : 0f;
        item._Time = Random.value * 5f;

        LifeArtSO art = LifeArt.Asset;
        if (art != null && art.Glow != null)
        {
            item._Glow = WorldProp.AddSprite(item.transform, "Quang_Sang", art.Glow, WorldProp.UPRIGHT_LAYER, WorldProp.UPRIGHT_ORDER - 1);
            Vector2 size = art.Glow.bounds.size;
            item._GlowScale = new Vector3(1.7f / size.x, .75f / size.y, 1f);
            item._Glow.transform.localScale = item._GlowScale;
            item._Glow.color = new Color(1f, .93f, .45f, .85f);
        }

        return item;
    }

    public virtual void Take()
    {
        if (this.IsTaken) return;

        this._TakeTimer = 0f;
        if (this._Glow != null) this._Glow.enabled = false;
        AudioManager.Play(SoundId.POP);
    }

    protected virtual void Update()
    {
        this._Time += Time.deltaTime;

        if (this.IsTaken)
        {
            this._TakeTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(this._TakeTimer / TAKE_TIME);
            this._Renderer.transform.localPosition = this._Home + Vector3.up * (1.6f * progress);
            this._Renderer.transform.localScale = this._Scale * (1f + .25f * Mathf.Sin(progress * Mathf.PI)) * (1f - progress * progress);
            if (progress >= 1f) Destroy(this.gameObject);
            return;
        }

        float wave = Mathf.Sin(this._Time * BOB_SPEED);
        this._Renderer.transform.localPosition = this._Home + Vector3.up * (this._BobHeight * (.5f + .5f * wave));
        if (this._Glow != null) this._Glow.transform.localScale = this._GlowScale * (1f + .08f * wave);
    }
}
