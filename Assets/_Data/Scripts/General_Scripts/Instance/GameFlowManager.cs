using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Luồng chính của màn chơi: vào game -> hướng dẫn lần đầu -> cốt truyện,
/// bị chó cắn -> panel End Game -> đi tiêm phòng dại -> chơi tiếp.
/// </summary>
public class GameFlowManager : Singleton<GameFlowManager>
{
    public const string BEGIN_SCENE = "Scene_Begin";

    [Header("End Game")]
    [SerializeField] protected UIGameOverPanel _GameOverPanel;
    [Tooltip("Tiêm xong thì đứng ở đây (trước Trạm xá)")]
    [SerializeField] protected Vector2 _ClinicPosition = new Vector2(15f, -2f);
    [SerializeField] protected int _VaccineFee = 50;
    [Tooltip("Khựng lại chừng này giây rồi mới hiện panel, để người chơi kịp thấy mình bị cắn")]
    [SerializeField] protected float _BittenFreezeTime = .55f;
    [Tooltip("Tỉnh dậy mà còn ít hơn chừng này thì cô y tá cho thêm, để lần sau vẫn có cái phòng thân")]
    [SerializeField] protected int _MinSlipper = 2;
    [SerializeField] protected int _MinBanana = 1;

    [Header("Điều khiển")]
    [Tooltip("Đẩy nhẹ joystick thì đi rón rén, cần cho màn lẻn vào sân. Người chơi vẫn tắt được trong Cài đặt")]
    [SerializeField] protected bool _WalkSlowByDefault = true;

    public static event Action<DogObjCtrl> OnBittenStarted;

    public bool IsGameOver { get; private set; }

    private object _RevivedIn;
    private object CurrentJob => QuestManager.IsRunning ? QuestManager.Instance.Run : MissionManager.Instance != null ? MissionManager.Instance.Current : (object)null;

    protected override void Awake()
    {
        base.Awake();
        GameSettings.WalkSlowDefault = this._WalkSlowByDefault;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        PlayerReceiver.OnBitten += this.HandleBitten;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        PlayerReceiver.OnBitten -= this.HandleBitten;
        GameSettings.WalkSlowDefault = false;
    }

    protected override void Start()
    {
        base.Start();
        this.StartCoroutine(this.BeginRoutine());
    }

    protected virtual IEnumerator BeginRoutine()
    {
        // Đi từ màn mở đầu vào: chờ cánh cổng loading mở hết
        while (UILoadingScreen.IsLoading) yield return null;
        yield return new WaitForSecondsRealtime(.4f);

        if (AreaGuideManager.Instance != null)
        {
            AreaGuideManager.Instance.ShowStartGuide();
            while (GamePause.IsPaused) yield return null;
        }

        if (MissionManager.Instance == null) yield break;

        SaveData data = GameSaver.Instance != null ? GameSaver.Instance.Data : new SaveData();
        MissionManager.Instance.Begin(data.MissionIndex, (MissionPhase)data.MissionPhase);
    }

    // =========================================================
    // BỊ CHÓ CẮN
    // =========================================================

    protected virtual void HandleBitten(DogObjCtrl dog)
    {
        if (this.IsGameOver) return;

        // Chó đã hiền, chỉ rượt theo xin ăn: mất món chứ không phải đi tiêm
        if (DogHunger.IsActive)
        {
            DogHunger.Instance.HandleCaught(dog);
            return;
        }

        this.IsGameOver = true;
        this.StartCoroutine(this.BittenRoutine(dog));
    }

    protected virtual IEnumerator BittenRoutine(DogObjCtrl dog)
    {
        GamePause.Push(this);
        GameSettings.Vibrate();
        OnBittenStarted?.Invoke(dog);

        if (GameSaver.Instance != null) GameSaver.Instance.Data.BittenCount++;

        yield return new WaitForSecondsRealtime(this._BittenFreezeTime);

        int fee = PlayerCtrl.Instance != null
            ? Mathf.Min(this._VaccineFee, PlayerCtrl.Instance.PlayerWallet.Money)
            : 0;

        bool isCarrying = MissionManager.Instance != null && MissionManager.Instance.Phase == MissionPhase.Return;
        // Mỗi nhiệm vụ chỉ được đứng dậy một lần nhờ xem quảng cáo
        bool canRevive = this._RevivedIn == null || this._RevivedIn != this.CurrentJob;
        this._GameOverPanel.Show(fee, isCarrying, this.ContinueAfterBitten, this.GoHome, canRevive ? this.ReviveHere : (Action)null);
    }

    /// <summary>Trả tiền tiêm, tỉnh dậy ở Trạm xá. Ruộng, tiền, đồ đạc còn nguyên, chỉ mất lượt lấy đồ này.</summary>
    protected virtual void ContinueAfterBitten()
    {
        this.RecoverPlayer();

        this.IsGameOver = false;
        GamePause.Pop(this);
    }

    /// <summary>Xem quảng cáo xong: đứng dậy ngay tại chỗ, còn nguyên món đồ. Bầy chó lùi về chỗ canh.</summary>
    protected virtual void ReviveHere()
    {
        this._RevivedIn = this.CurrentJob;
        PlayerCtrl player = PlayerCtrl.Instance;
        player.ObjMovement.Rigidbody2D.velocity = Vector2.zero;
        if (player.PlayerReceiver != null) player.PlayerReceiver.StartProtect();
        if (DogYard.Instance != null) DogYard.Instance.ResetDogs();

        this.IsGameOver = false;
        GamePause.Pop(this);
        UIToast.ShowKey("over.revived");
    }

    protected virtual void RecoverPlayer()
    {
        PlayerCtrl player = PlayerCtrl.Instance;

        player.PlayerWallet.SpendMoney(Mathf.Min(this._VaccineFee, player.PlayerWallet.Money));
        player.ObjMovement.Rigidbody2D.velocity = Vector2.zero;
        player.ObjMovement.Rigidbody2D.position = this._ClinicPosition;
        player.transform.position = this._ClinicPosition;
        FindObjectOfType<CameraFollower>()?.Snap();
        if (player.PlayerReceiver != null) player.PlayerReceiver.StartProtect();

        this.GiveSupplies(player.PlayerInventory);

        if (MissionManager.Instance != null) MissionManager.Instance.HandleBitten();
        if (QuestManager.IsWorking) QuestManager.Instance.HandleCaught("quest.fail.bitten");
        if (DogYard.Instance != null) DogYard.Instance.ResetDogs();
        if (GameSaver.Instance != null && GameSettings.AutoSave) GameSaver.Instance.SaveNow();
    }

    protected virtual void GiveSupplies(PlayerInventory inventory)
    {
        int slipper = this._MinSlipper - inventory.GetAmount(ItemType.Slipper);
        int banana = this._MinBanana - inventory.GetAmount(ItemType.Banana);

        if (slipper > 0) inventory.AddItem(ItemType.Slipper, slipper);
        if (banana > 0) inventory.AddItem(ItemType.Banana, banana);
        if (slipper > 0 || banana > 0) UIToast.ShowKey("over.supply");
    }

    // =========================================================
    // VỀ TRANG CHỦ
    // =========================================================

    public virtual void GoHome()
    {
        // Bấm Trang chủ ngay trên panel End Game: vẫn tính là đã đi tiêm
        if (this.IsGameOver) this.RecoverPlayer();
        else if (GameSaver.Instance != null) GameSaver.Instance.SaveNow();

        UILoadingScreen.Load(BEGIN_SCENE);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnBittenStarted = null;
}
