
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