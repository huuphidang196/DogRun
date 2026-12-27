using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hết cốt truyện, bầy chó đã hiền nhưng ngửi thấy món thơm Tí đang ôm thì vẫn chạy theo xin ăn.
/// Đuổi kịp thì chúng ăn vụng mất món chứ không cắn. Trước khi hết cốt truyện thì chó vẫn dữ như thường.
/// </summary>
public class DogHunger : Singleton<DogHunger>
{
    [Tooltip("Mỗi lần giao hàng có bao nhiêu con thèm ăn")]
    [SerializeField] protected int _HungryCount = 3;
    [Tooltip("Ở xa chừng này vẫn ngửi thấy")]
    [SerializeField] protected float _SmellRange = 24f;
    [SerializeField] protected float _SniffTime = .9f;
    [Tooltip("Lúc mới nhận món thì chó chưa ngửi thấy ngay")]
    [SerializeField] protected float _FirstDelay = 3f;

    [Header("Độ khó (như trong MissionSO)")]
    [SerializeField] protected float _SpeedScale = .8f;
    [SerializeField] protected float _LeashScale = 2.4f;
    [SerializeField] protected float _AttackInterval = 1.5f;

    private readonly List<DogObjCtrl> _Hungry = new List<DogObjCtrl>();
    private Action _OnStolen;
    private float _Timer;

    /// <summary>Đang có món thơm và chó đang ở chế độ xin ăn (chỉ khi chó đã hiền).</summary>
    public static bool IsActive { get; private set; }

    public static bool IsHungry(DogObjCtrl dog) => Instance != null && Instance._Hungry.Contains(dog);

    public static void Begin(Action onStolen)
    {
        if (Instance != null) Instance.StartSmell(onStolen);
    }

    public static void End()
    {
        if (Instance != null) Instance.StopSmell();
    }

    protected virtual void StartSmell(Action onStolen)
    {
        this._OnStolen = onStolen;
        this._Timer = this._FirstDelay;
        this._Hungry.Clear();

        if (DogYard.Instance == null || AreaManager.Instance == null || !AreaManager.Instance.IsPeaceful) return;

        List<DogObjCtrl> dogs = DogYard.Instance.Dogs.FindAll(x => x.gameObject.activeInHierarchy && x != CompanionManager.CurrentDog);
        while (dogs.Count > this._HungryCount) dogs.RemoveAt(UnityEngine.Random.Range(0, dogs.Count));
        this._Hungry.AddRange(dogs);

        DogYard.Instance.SetDifficulty(this._SpeedScale, this._LeashScale, 0f, 1, this._AttackInterval);
        IsActive = true;
    }

    protected virtual void StopSmell()
    {
        this._OnStolen = null;
        IsActive = false;

        foreach (DogObjCtrl dog in this._Hungry)
        {
            if (dog == null) continue;
            dog.DogInputData.ClearTarget();
            dog.DogInputData.ClearAlarm();
        }

        this._Hungry.Clear();
    }

    protected virtual void Update()
    {
        if (!IsActive || GamePause.IsPaused || PlayerCtrl.Instance == null) return;

        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;
        this._Timer = this._SniffTime;

        if (HideSpot.IsHidden || AreaManager.IsPlayerInDogFreeArea()) return;

        Vector2 player = PlayerCtrl.Instance.transform.position;
        foreach (DogObjCtrl dog in this._Hungry)
        {
            if (!dog.gameObject.activeInHierarchy || Vector2.Distance(dog.transform.position, player) > this._SmellRange) continue;
            if (dog.DogAbilityBase is DogSleepingAbility sleeping) sleeping.WakeUp();
            dog.DogBrain.ReceiveAlert(null, player);
        }
    }

    /// <summary>Chó đuổi kịp: ăn mất món, vui vẻ vẫy đuôi.</summary>
    public virtual void HandleCaught(DogObjCtrl dog)
    {
        if (!IsActive) return;

        Action stolen = this._OnStolen;
        if (dog != null) PuffFx.Play((Vector2)dog.transform.position + Vector2.up * .8f, "ui_tim", .5f);
        AudioManager.Play(SoundId.EAT);
        PlayerCtrl.Instance.PlayerReceiver.StartProtect();

        this.StopSmell();
        stolen?.Invoke();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        IsActive = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsActive = false;
}
