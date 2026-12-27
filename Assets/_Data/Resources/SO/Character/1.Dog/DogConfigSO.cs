
using UnityEngine;

[CreateAssetMenu(
    fileName = "DogConfig",
    menuName = "SO/Character/Dog/Dog Config")]
public class DogConfigSO : ScriptableObject
{
    [Header("Identity")]
    public DogType DogType;

    [Header("Vision")]
    [Range(0f, 360f)]
    public float FOVAngle = 180f;

    public float InspectionRange = 12f;
    public float ChaseRange = 8f;
    public float AttackRange = 1.5f;
    public float ScanInterval = 0.2f;

    [Header("Movement")]
    public float SpeedPatrol = 1f;
    public float SpeedInspection = 2f;
    public float SpeedChase = 5f;
    public float SpeedReturnHome = 1f;
    public float SpeedAbility = 3f; //special for jump

    [Header("Combat")]
    public float StunDuration = 3f;

    [Header("Ability")]
    public bool CanJumpOverBanana;
    public bool CanJumpOverSlipper;
    public bool CanAlertOthers;
    public float DogAbilityTimer = 0.6f; // using for all dog

    [Header("Search")]
    [SerializeField] private float _SearchRadius = 2.5f;
    [SerializeField] private float _SearchDuration = 4f;

    public float SearchRadius => this._SearchRadius;
    public float SearchDuration => this._SearchDuration;

    [Header("Idle")]
    [SerializeField] private float _MinIdleTime = 0.5f;
    [SerializeField] private float _MaxIdleTime = 5f;

    public float MinIdleTime => this._MinIdleTime;
    public float MaxIdleTime => this._MaxIdleTime;

    [Header("Stuck")]
    [Tooltip("Mỗi bao lâu kiểm tra kẹt một lần (giây)")]
    [SerializeField] private float _StuckTime = 1.5f;

    [Tooltip("Trong StuckTime nhích ít hơn khoảng này thì coi là kẹt")]
    [SerializeField] private float _StuckMinDistance = 0.2f;

    [Tooltip("Số lần thử thoát kẹt tối đa (đổi điểm / đi vòng)")]
    [SerializeField] private int _MaxStuckRetries = 3;

    [Tooltip("Khoảng cách đi vòng khi kẹt")]
    [SerializeField] private float _DetourDistance = 2f;

    [Tooltip("Thời gian đi vòng tối đa rồi quay lại đuổi (giây)")]
    [SerializeField] private float _DetourMaxTime = 1.5f;

    public float StuckTime => this._StuckTime;
    public float StuckMinDistance => this._StuckMinDistance;
    public int MaxStuckRetries => this._MaxStuckRetries;
    public float DetourDistance => this._DetourDistance;
    public float DetourMaxTime => this._DetourMaxTime;

    // =========================================================
    // BẢN MỚI (Scene_AI_9). Để mặc định (0 hoặc tắt) thì chó chạy y như bản cũ.
    // =========================================================

    [Header("Sprint (chạy nước rút khi đuổi)")]
    [Tooltip("Tốc độ nước rút. 0 = không có nước rút, luôn đuổi bằng SpeedChase")]
    public float SprintSpeed = 0f;
    [Tooltip("Nước rút được chừng này giây thì mệt")]
    public float SprintTime = 3f;
    [Tooltip("Tốc độ đuổi trong lúc mệt")]
    public float TiredSpeed = 6f;
    [Tooltip("Mệt chừng này giây thì nước rút lại được")]
    public float TiredTime = 4f;

    [Header("Bite (vồ cắn)")]
    [Tooltip("Gầm báo trước chừng này giây rồi mới vồ, để người chơi kịp né. 0 = không cắn, chỉ diễn hoạt ảnh như bản cũ")]
    public float BiteWindup = 0f;
    [Tooltip("Cú vồ đầu tiên của mỗi lần đuổi gầm lâu thêm chừng này giây, cho người chơi kịp phản ứng. 0 = như các cú sau")]
    public float FirstWindupExtra = 0f;
    [Tooltip("Gầm xong thì khựng lại thủ thế chừng này giây và chốt hướng. Càng dài càng dễ né. 0 = nhảy ngay")]
    public float BiteAimTime = 0f;
    [Tooltip("Tốc độ và thời gian của cú vồ. Hướng vồ đã chốt nên đổi hướng chạy là thoát")]
    public float BiteLungeSpeed = 12f;
    public float BiteLungeTime = 0.3f;
    [Tooltip("Trong lúc vồ mà cách player không quá khoảng này thì cắn trúng")]
    public float BiteRadius = 0.95f;
    [Tooltip("Vồ hụt thì đứng thở chừng này giây")]
    public float BiteRecover = 0.9f;

    [Header("Pack (phối hợp cả bầy)")]
    [Tooltip("Con gần nhất đuổi thẳng, con sau chặn đầu, con sau nữa vòng sang hai bên")]
    public bool UsePackTactic = false;
    [Tooltip("Chó đang ở trong sân cũng chạy tới khi có báo động")]
    public bool HearAlarmAtHome = false;
    [Tooltip("Báo động chỉ đúng chỗ player đang đứng, thay vì chỗ con chó báo động")]
    public bool AlarmPlayerPosition = false;
    [Tooltip("Player lấy đồ trong sân thì con này ra chặn cổng")]
    public bool GuardGate = false;
    [Tooltip("Vừa phát hiện player thì đứng khựng, sủa chừng này giây rồi mới đuổi")]
    public float SpotDelay = 0f;
    [Tooltip("Player khuất sau vật cản chừng này giây thì chó vẫn đoán được đường mà đuổi. 0 = khuất là mất dấu ngay như bản cũ")]
    public float ChaseMemory = 0f;
    [Tooltip("Đuổi ra xa sân quá chừng này unit thì bỏ cuộc, quay về. 0 = đuổi tới khi mất dấu như bản cũ")]
    public float LeashDistance = 0f;
    [Tooltip("Bỏ cuộc rồi thì trong chừng này giây không đuổi lại")]
    public float GiveUpTime = 5f;
    [Tooltip("Tốc độ lúc đánh hơi tìm quanh. 0 = dùng SpeedPatrol như bản cũ")]
    public float SearchSpeed = 0f;

    [Header("Noise (tiếng động của player)")]
    [Tooltip("Chó thính tai: chạy thì nghe từ xa, đi nhẹ thì phải lại gần mới nghe, đứng yên thì không nghe")]
    public bool HearByNoise = false;
    [Tooltip("Tiếng sủa gọi bầy của con này vang xa bao nhiêu. 0 = con nào cũng nghe như bản cũ")]
    public float AlarmReach = 0f;
    [Tooltip("Chó thính tai nghe được player chạy từ xa bao nhiêu. 0 = gấp đôi InspectionRange như bản cũ")]
    public float HearRange = 0f;
    [Tooltip("Chó đang ngủ giật mình tỉnh dậy khi player chạy trong khoảng này. 0 = ngủ đủ giờ mới dậy như bản cũ")]
    public float WakeUpRange = 0f;
    [Tooltip("Player đi rón rén hoặc đứng yên thì tầm nhìn còn lại bao nhiêu phần (chưa sinh nghi mới tính). 1 = không đổi")]
    [Range(0.3f, 1f)] public float SneakSightScale = 1f;

    [Header("Movement (tăng tốc, hãm lại, vây quanh)")]
    [Tooltip("Tăng tốc nhanh cỡ nào (đơn vị/giây, mỗi giây). 0 = đổi tốc độ tức thì như bản cũ")]
    public float Acceleration = 0f;
    [Tooltip("Hãm lại nhanh cỡ nào. 0 = dừng khựng ngay như bản cũ")]
    public float Deceleration = 0f;
    [Tooltip("Áp sát mà chưa tới lượt vồ thì chạy vòng quanh player ở khoảng cách này, lớn hơn AttackRange. 0 = không vây")]
    public float CircleRadius = 0f;
    [Tooltip("Tốc độ đi vòng quanh lúc player đứng yên")]
    public float CircleSpeed = 2.2f;
    [Tooltip("Gầm rồi mà player chạy mất thì chừng này giây sau mới gầm lại. 0 = gầm liên tục")]
    public float GrowlCooldown = 0f;
    [Tooltip("Hai con chạy gần nhau hơn khoảng này thì tự dạt sang bên, không húc vào nhau rồi đứng khựng. 0 = chặn cứng nhau như bản cũ")]
    public float SeparateRadius = 0f;
    [Tooltip("Dạt sang bên nhanh cỡ nào")]
    public float SeparateSpeed = 3f;

    [Header("Close sense (nhận ra người ở sát bên)")]
    [Tooltip("Gần hơn khoảng này thì chó biết ngay có người dù đang quay lưng hay bị đống rơm che. Nên lớn hơn AttackRange. 0 = như bản cũ")]
    public float CloseSenseRange = 0f;

    [Header("Animation (nhịp hoạt ảnh theo tốc độ)")]
    [Tooltip("Bật: bước chân nhanh chậm theo tốc độ thật nên không bị trượt chân")]
    public bool SyncAnimation = false;
    [Tooltip("Đi với tốc độ này thì hoạt ảnh đi bộ chạy đúng nhịp gốc")]
    public float WalkAnimSpeed = 1.7f;
    [Tooltip("Chạy với tốc độ này thì hoạt ảnh chạy đúng nhịp gốc")]
    public float RunAnimSpeed = 6.5f;
    [Tooltip("Nhịp thở lúc đứng yên, 1 = nhịp gốc")]
    public float IdleAnimRate = 1f;

    [Header("Special (động tác riêng của từng con)")]
    [Tooltip("Diễn động tác riêng vào lúc nào")]
    public DogSpecialMoment SpecialMoment = DogSpecialMoment.None;
    [Tooltip("Động tác riêng dài bao lâu (giây)")]
    public float SpecialTime = 1.1f;
}

public enum DogSpecialMoment
{
    None,
    OnSpot,     // vừa phát hiện player (Leader ra lệnh, Alarm ngửa cổ sủa)
    OnInspect,  // nghe hoặc thấy gì đó khả nghi (Listener dựng tai, Clever nghiêng đầu tính)
    OnIdle,     // lúc đứng nghỉ (Tracker đánh hơi, Patrol canh gác)
    OnWake      // vừa ngủ dậy (Sleeper vươn vai)
}

public enum DogType
{
    Leader,  //DogAbilityTimer = time jumpping
    Listener, //DogAbilityTimer = time listenning
    Tracker, //DogAbilityTimer = time searching
    Alarm,  //DogAbilityTimer = time alarm
    Sleeper,  //DogAbilityTimer = time Slepping
    Patrol,  //DogAbilityTimer = time patrol
    Clever   //DogAbilityTimer = time jumpping
}