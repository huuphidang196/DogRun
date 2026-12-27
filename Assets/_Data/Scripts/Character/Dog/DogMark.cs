using UnityEngine;

/// <summary>
/// Dấu bật lên trên đầu chó để người chơi đọc được nó đang nghĩ gì:
/// ? = nghi ngờ, ! = đã thấy player, dấu giận = đang gầm, sắp vồ (phải né ngay).
/// </summary>
public class DogMark : DogCtrlAbstract
{
    private const float POP_TIME = .16f;
    private const float FADE_TIME = .18f;

    [SerializeField] protected SpriteRenderer _Renderer;
    [SerializeField] protected Sprite _SpriteSpot;
    [SerializeField] protected Sprite _SpriteDoubt;
    [SerializeField] protected Sprite _SpriteGrowl;
    [SerializeField] protected float _Size = .5f;

    private DogAttackState _AttackState;
    private float _Timer;
    private float _Time;

    protected override void OnEnable()
    {
        base.OnEnable();

        this._Renderer.enabled = false;
        this.DogObjCtrl.DogBrain.OnStateChanged += this.HandleStateChanged;

        this._AttackState = this.DogObjCtrl.GetComponentInChildren<DogAttackState>(true);
        if (this._AttackState != null) this._AttackState.OnGrowl += this.ShowGrowl;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (this.DogObjCtrl != null && this.DogObjCtrl.DogBrain != null)
            this.DogObjCtrl.DogBrain.OnStateChanged -= this.HandleStateChanged;

        if (this._AttackState != null) this._AttackState.OnGrowl -= this.ShowGrowl;
    }

    protected virtual void HandleStateChanged(DogState oldState, DogState newState)
    {
        switch (newState)
        {
            case DogState.Chase:
                if (oldState != DogState.Attack) this.Show(this._SpriteSpot, .9f);
                break;

            case DogState.Inspect:
            case DogState.Search:
                this.Show(this._SpriteDoubt, 1.2f);
                break;

            case DogState.Stun:
            case DogState.Sleep:
                this._Renderer.enabled = false;
                break;
        }
    }

    protected virtual void ShowGrowl() => this.Show(this._SpriteGrowl, .55f);

    protected virtual void Show(Sprite sprite, float time)
    {
        if (sprite == null) return;

        this._Renderer.sprite = sprite;
        this._Renderer.enabled = true;
        this._Time = time;
        this._Timer = 0f;
        this.Apply();
    }

    protected virtual void Update()
    {
        if (!this._Renderer.enabled) return;

        this._Timer += Time.deltaTime;

        if (this._Timer >= this._Time)
        {
            this._Renderer.enabled = false;
            return;
        }

        this.Apply();
    }

    // Bật ra nảy quá cỡ một chút, đứng yên, rồi mờ đi
    protected virtual void Apply()
    {
        float pop = Mathf.Clamp01(this._Timer / POP_TIME);
        float scale = this._Size * (pop + .35f * Mathf.Sin(pop * Mathf.PI));
        this._Renderer.transform.localScale = Vector3.one * scale;

        Color color = this._Renderer.color;
        color.a = Mathf.Clamp01((this._Time - this._Timer) / FADE_TIME);
        this._Renderer.color = color;
    }
}
