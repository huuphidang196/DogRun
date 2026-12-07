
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