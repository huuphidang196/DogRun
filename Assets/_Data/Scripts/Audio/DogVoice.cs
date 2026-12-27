using UnityEngine;

/// <summary>
/// Tiếng của một con chó: sủa khi đuổi, gầm trước khi vồ, rên khi choáng, ngáy khi ngủ, hít hít khi đánh hơi.
/// Mỗi con một giọng (Pitch), càng gần càng to.
/// </summary>
public class DogVoice : DogCtrlAbstract
{
    private const int MAX_BARKS = 3;    // cả bầy sủa cùng lúc nhiều nhất chừng này tiếng

    [Tooltip("Giọng: nhỏ hơn 1 là trầm (chó to), lớn hơn 1 là cao (chó nhỏ)")]
    [SerializeField] protected float _Pitch = 1f;
    [SerializeField] protected Vector2 _BarkInterval = new Vector2(.75f, 1.7f);

    [Header("Khoảng cách (to hết cỡ, tắt hẳn)")]
    [SerializeField] protected Vector2 _BarkRange = new Vector2(5f, 28f);
    [SerializeField] protected Vector2 _GrowlRange = new Vector2(3f, 12f);
    [SerializeField] protected Vector2 _SnoreRange = new Vector2(1.5f, 10f);

    private DogAttackState _AttackState;
    private AudioManager.SoundLoop _SnoreLoop;
    private float _BarkTimer;

    protected override void OnEnable()
    {
        base.OnEnable();

        this.DogObjCtrl.DogBrain.OnStateChanged += this.HandleStateChanged;

        this._AttackState = this.DogObjCtrl.GetComponentInChildren<DogAttackState>(true);
        if (this._AttackState == null) return;

        this._AttackState.OnGrowl += this.PlayGrowl;
        this._AttackState.OnLunge += this.PlaySnap;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        this.StopSnore();
        if (this.DogObjCtrl != null && this.DogObjCtrl.DogBrain != null)
            this.DogObjCtrl.DogBrain.OnStateChanged -= this.HandleStateChanged;

        if (this._AttackState == null) return;

        this._AttackState.OnGrowl -= this.PlayGrowl;
        this._AttackState.OnLunge -= this.PlaySnap;
    }

    protected virtual void HandleStateChanged(DogState oldState, DogState newState)
    {
        if (oldState == DogState.Sleep) this.StopSnore();

        switch (newState)
        {
            case DogState.Chase:
                // Vừa vồ hụt quay lại đuổi thì khoan sủa ngay
                this._BarkTimer = oldState == DogState.Attack ? Random.Range(.3f, .8f) : 0f;
                break;

            case DogState.Stun:
                AudioManager.PlayFollow(SoundId.DOG_WHINE, this.transform, 4f, 22f, 1f, this._Pitch);
                break;

            case DogState.Inspect:
            case DogState.Search:
                AudioManager.PlayFollow(SoundId.DOG_SNIFF, this.transform, 2f, 11f, 1f, this._Pitch);
                break;

            case DogState.Sleep:
                this._SnoreLoop = AudioManager.Loop(
                    SoundId.DOG_SNORE, this.transform, this.transform.position, this._SnoreRange.x, this._SnoreRange.y);
                break;
        }
    }

    protected virtual void Update()
    {
        if (this.DogObjCtrl.DogBrain.CurrentState != DogState.Chase) return;

        this._BarkTimer -= Time.deltaTime;
        if (this._BarkTimer > 0f) return;

        this._BarkTimer = Random.Range(this._BarkInterval.x, this._BarkInterval.y);
        if (AudioManager.CountPlaying(SoundId.DOG_BARK) >= MAX_BARKS) return;

        AudioManager.PlayFollow(SoundId.DOG_BARK, this.transform, this._BarkRange.x, this._BarkRange.y, 1f, this._Pitch);
    }

    protected virtual void PlayGrowl() =>
        AudioManager.PlayFollow(SoundId.DOG_GROWL, this.transform, this._GrowlRange.x, this._GrowlRange.y, 1f, this._Pitch);

    protected virtual void PlaySnap() =>
        AudioManager.PlayFollow(SoundId.DOG_SNAP, this.transform, 4f, 16f, 1f, this._Pitch);

    protected virtual void StopSnore()
    {
        this._SnoreLoop?.Stop(.25f);
        this._SnoreLoop = null;
    }
}
