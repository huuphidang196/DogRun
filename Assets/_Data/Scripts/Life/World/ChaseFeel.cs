using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cảm giác lúc bị rượt: né sát cú vồ thì chậm lại một thoáng và được ít xu, thoát cả bầy thì Tí thở phào,
/// ném dép trúng thì máy rung nhẹ.
/// </summary>
public class ChaseFeel : StandMonoBehaviour
{
    [Header("Né sát")]
    [Tooltip("Chó vồ hụt mà Tí ở gần chừng này thì tính là né sát")]
    [SerializeField] protected float _CloseDistance = 2.7f;
    [SerializeField, Range(.1f, 1f)] protected float _SlowScale = .35f;
    [SerializeField] protected float _SlowTime = .3f;
    [SerializeField] protected int _DodgeMoney = 5;
    [SerializeField] protected float _CoolTime = 2.5f;

    [Header("Thoát cả bầy")]
    [SerializeField] protected int _PackSize = 2;

    private readonly List<DogAttackState> _Attacks = new List<DogAttackState>();
    private float _ReadyAt;
    private int _MostChasers;
    private Coroutine _SlowRoutine;

    protected override void Start()
    {
        base.Start();
        if (DogYard.Instance == null) return;

        foreach (DogObjCtrl dog in DogYard.Instance.Dogs)
        {
            DogAttackState attack = dog.GetComponentInChildren<DogAttackState>(true);
            if (attack == null) continue;

            this._Attacks.Add(attack);
            attack.OnMiss += this.HandleMiss;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ItemThrowableDespawn.OnEnded += this.HandleThrowEnded;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ItemThrowableDespawn.OnEnded -= this.HandleThrowEnded;
    }

    protected virtual void OnDestroy()
    {
        foreach (DogAttackState attack in this._Attacks) if (attack != null) attack.OnMiss -= this.HandleMiss;
    }

    protected virtual void HandleMiss()
    {
        if (Time.time < this._ReadyAt || GamePause.IsPaused || PlayerCtrl.Instance == null) return;

        bool isClose = DogYard.Instance.Dogs.Exists(x => x.gameObject.activeInHierarchy && x.DogBrain.CurrentState == DogState.Attack &&
            Vector2.Distance(x.transform.position, PlayerCtrl.Instance.transform.position) < this._CloseDistance);
        if (!isClose) return;

        this._ReadyAt = Time.time + this._CoolTime;
        PlayerCtrl.Instance.PlayerWallet.AddMoney(this._DodgeMoney);
        SpeechBubble.Say(PlayerCtrl.Instance.transform, 1.75f, LanguageManager.Get("feel.dodge"), .9f);
        AudioManager.Play(SoundId.DODGE);

        if (this._SlowRoutine != null) this.StopCoroutine(this._SlowRoutine);
        this._SlowRoutine = this.StartCoroutine(this.SlowTimeRoutine());
    }

    protected virtual IEnumerator SlowTimeRoutine()
    {
        for (float passed = 0f; passed < this._SlowTime; passed += Time.unscaledDeltaTime)
        {
            // Có bảng nào mở ra giữa chừng thì để GamePause giữ thời gian
            if (GamePause.IsPaused) yield break;

            Time.timeScale = Mathf.Lerp(this._SlowScale, 1f, Mathf.Pow(passed / this._SlowTime, 3f));
            yield return null;
        }

        if (!GamePause.IsPaused) Time.timeScale = 1f;
        this._SlowRoutine = null;
    }

    protected virtual void HandleThrowEnded(ItemThrowableCtrl item, ThrowEndReason reason)
    {
        if (reason == ThrowEndReason.HitDog) GameSettings.Tap(30);
    }

    protected virtual void Update()
    {
        int chasers = DogPack.ChaserCount;
        this._MostChasers = Mathf.Max(this._MostChasers, chasers);
        if (chasers > 0 || this._MostChasers == 0) return;

        bool isBitten = GameFlowManager.Instance != null && GameFlowManager.Instance.IsGameOver;
        if (this._MostChasers >= this._PackSize && !isBitten && !GamePause.IsPaused)
        {
            SpeechBubble.Say(PlayerCtrl.Instance.transform, 1.75f, LanguageManager.Get("feel.escape"), 1.6f);
            PuffFx.Play(WorldProp.PlayerFoot + Vector2.up * 1.8f, "ic_mo_hoi", .3f);
        }

        this._MostChasers = 0;
    }
}
