using System.Collections;
using UnityEngine;

/// <summary>
/// Đống rơm để Tí chui vào nấp. Nấp được vài giây, chó và ngỗng mất dấu, đánh hơi quanh rồi bỏ đi.
/// Có con nào ở sát bên thì nó thấy mất rồi, không nấp được.
/// </summary>
public class HideSpot : StandMonoBehaviour
{
    private const float ENTER_TIME = .25f;

    [SerializeField] protected Interactable _Interactable;
    [Tooltip("Hình đống rơm, rung nhẹ khi có Tí bên trong")]
    [SerializeField] protected Transform _Shape;
    [SerializeField] protected float _HideTime = 5f;
    [SerializeField] protected float _CoolTime = 14f;
    [SerializeField] protected float _TooClose = 3.2f;

    private static HideSpot _Current;
    private float _ReadyAt;
    private Vector3 _ShapeScale;

    /// <summary>Tí đang nấp: không con nào thấy, nghe hay ngửi được.</summary>
    public static bool IsHidden => _Current != null;

    protected override void Awake()
    {
        base.Awake();
        if (this._Shape != null) this._ShapeScale = this._Shape.localScale;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Interactable.Condition = () => _Current == null && Time.time >= this._ReadyAt && !QuestManager.Instance.PlayerCarry.IsCarryingBig;
        this._Interactable.OnUsed += this.Enter;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Interactable.OnUsed -= this.Enter;
        if (_Current == this) this.ShowPlayer(true);
    }

    protected virtual void Enter()
    {
        if (this.IsSeen())
        {
            UIToast.ShowKey("hide.seen");
            return;
        }

        this.StartCoroutine(this.HideRoutine());
    }

    protected virtual bool IsSeen()
    {
        Vector2 position = this.transform.position;
        if (Chaser.IsAnyHunting(position, this._TooClose)) return true;
        return DogYard.Instance != null && DogYard.Instance.Dogs.Exists(x =>
            x.gameObject.activeInHierarchy && x.DogInputData.VisionDetected && ((Vector2)x.transform.position - position).sqrMagnitude < this._TooClose * this._TooClose);
    }

    protected virtual IEnumerator HideRoutine()
    {
        _Current = this;
        this.ShowPlayer(false);
        PlayerBuff.Lock(this._HideTime + ENTER_TIME);
        PuffFx.Play((Vector2)this.transform.position + Vector2.up * .6f, "ui_rom", .5f);
        AudioManager.Play(SoundId.RUSTLE);

        for (float time = 0f; time < this._HideTime; time += Time.deltaTime)
        {
            if (this._Shape != null)
            {
                float wave = Mathf.Sin(time * 9f) * .02f * Mathf.Clamp01(1.4f - time);
                this._Shape.localScale = new Vector3(this._ShapeScale.x * (1f + wave), this._ShapeScale.y * (1f - wave), this._ShapeScale.z);
            }

            // Đẩy cần thật mạnh sau một giây thì chui ra sớm
            if (time > 1f && GameDataManager.Instance.Player_Direction.sqrMagnitude > .8f) break;
            yield return null;
        }

        if (this._Shape != null) this._Shape.localScale = this._ShapeScale;
        PlayerBuff.Unlock();
        this.ShowPlayer(true);
        _Current = null;
        this._ReadyAt = Time.time + this._CoolTime;
        AudioManager.Play(SoundId.RUSTLE);
    }

    protected virtual void ShowPlayer(bool isShow)
    {
        if (PlayerCtrl.Instance == null) return;
        foreach (SpriteRenderer renderer in PlayerCtrl.Instance.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Color color = renderer.color;
            color.a = isShow ? renderer.name == "Bong_Chan" ? .42f : 1f : 0f;
            renderer.color = color;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _Current = null;
}
