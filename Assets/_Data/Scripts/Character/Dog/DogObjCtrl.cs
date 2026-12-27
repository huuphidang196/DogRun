
using UnityEngine;
using Pathfinding;

public class DogObjCtrl : ObjCtrl
{
    [Header("Config")]
    [SerializeField] protected DogConfigSO _DogConfig;
    public DogConfigSO DogConfig => this._DogConfig;

    public DogInputMovement DogInputMovement =>
        this._ObjInputMovement as DogInputMovement;

    [SerializeField] protected DogMovementNavigation _DogMovementNavigation;
    public DogMovementNavigation DogMovementNavigation =>
        this._DogMovementNavigation;

    [SerializeField] protected AIPath _AIPath;
    public AIPath AIPath => this._AIPath;

    [Header("AI")]
    [SerializeField] protected DogInputData _dogInputData;
    public DogInputData DogInputData => this._dogInputData;

    [SerializeField] protected DogBrain _DogBrain;
    public DogBrain DogBrain => this._DogBrain;

    [SerializeField] protected DogVision _DogVision;
    public DogVision DogVision => this._DogVision;

    [SerializeField] protected DogStuckDetector _DogStuckDetector;
    public DogStuckDetector DogStuckDetector => this._DogStuckDetector;

    [Header("Receiver")]
    [SerializeField] protected DogReceiver _DogReceiver;
    public DogReceiver DogReceiver => this._DogReceiver;

    [SerializeField] protected DogCollisionController _DogCollisionController;
    public DogCollisionController DogCollisionController =>
        this._DogCollisionController;

    [Header("Abilities")]
    [SerializeField] protected DogAbilityBase _DogAbilityBase;
    public DogAbilityBase DogAbilityBase => this._DogAbilityBase;

    public DogModel DogModel => this._ObjModel as DogModel;

    /// <summary>Bản mới: chỗ con này canh giữ. PatrolRadius = 0 thì đi tuần khắp sân như bản cũ.</summary>
    public Vector2 PatrolCenter { get; private set; }
    public float PatrolRadius { get; private set; }

    public virtual void SetPatrolZone(Vector2 center, float radius)
    {
        this.PatrolCenter = center;
        this.PatrolRadius = Mathf.Max(0f, radius);
    }

    // Object cũ chưa gắn thì để trống: chó vẫn đuổi nhưng không cắn được
    [SerializeField] protected DogBiteInteraction _DogBiteInteraction;
    public DogBiteInteraction DogBiteInteraction => this._DogBiteInteraction;

    [SerializeField]
    protected DogPathValidator _DogPathValidator;

    public DogPathValidator DogPathValidator =>   this._DogPathValidator;
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadDogConfig();
        this.LoadAIPath();
        this.LoadDogInputData();
        this.LoadDogMovementNavigation();
        this.LoadDogBrain();
        this.LoadDogVision();
        this.LoadDogStuckDetector();
        this.LoadDogReceiver();
        this.LoadDogCollisionController();
        this.LoadDogAbilityBase();
        this.LoadDogPathValidator();
        this.LoadDogBiteInteraction();
    }

    protected virtual void LoadDogBiteInteraction()
    {
        if (this._DogBiteInteraction != null) return;

        this._DogBiteInteraction =
            GetComponentInChildren<DogBiteInteraction>(true);
    }
    protected virtual void LoadDogPathValidator()
    {
        if (this._DogPathValidator != null) return;

        this._DogPathValidator =
            GetComponent<DogPathValidator>();
    }
    protected virtual void LoadDogAbilityBase()
    {
        if (this._DogAbilityBase != null) return;

        this._DogAbilityBase =
            GetComponentInChildren<DogAbilityBase>(true);
    }
    protected virtual void LoadDogConfig()
    {
        if (this._DogConfig != null) return;

        string configName = this.gameObject.name + "SO";

        this._DogConfig = Resources.Load<DogConfigSO>(
            "SO/Character/1.Dog/" + configName
        );

        if (this._DogConfig == null)
        {
            Debug.LogError(
                "Cannot load DogConfigSO: " + configName,
                this.gameObject
            );
        }
    }

    protected virtual void LoadDogCollisionController()
    {
        if (this._DogCollisionController != null) return;

        this._DogCollisionController =
            GetComponentInChildren<DogCollisionController>(true);
    }

    protected virtual void LoadDogReceiver()
    {
        if (this._DogReceiver != null) return;

        this._DogReceiver =
            GetComponentInChildren<DogReceiver>(true);
    }

    protected virtual void LoadDogInputData()
    {
        if (this._dogInputData != null) return;

        this._dogInputData =
            GetComponentInChildren<DogInputData>(true);
    }

    protected virtual void LoadAIPath()
    {
        if (this._AIPath != null) return;

        this._AIPath = GetComponent<AIPath>();
    }

    protected virtual void LoadDogMovementNavigation()
    {
        if (this._DogMovementNavigation != null) return;

        this._DogMovementNavigation =
            GetComponentInChildren<DogMovementNavigation>(true);
    }

    protected virtual void LoadDogBrain()
    {
        if (this._DogBrain != null) return;

        this._DogBrain = GetComponent<DogBrain>();
    }

    protected virtual void LoadDogVision()
    {
        if (this._DogVision != null) return;

        this._DogVision =
            GetComponentInChildren<DogVision>(true);
    }

    protected virtual void LoadDogStuckDetector()
    {
        if (this._DogStuckDetector != null) return;

        this._DogStuckDetector =
            GetComponentInChildren<DogStuckDetector>(true);
    }
}
