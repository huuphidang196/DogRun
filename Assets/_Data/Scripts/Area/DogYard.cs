using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sân nhà ông Bảy: mỗi nhiệm vụ thả những con chó nào ra canh, canh ở đâu,
/// và cả bầy phản ứng ra sao khi có người lấy đồ trong sân.
/// </summary>
public class DogYard : Singleton<DogYard>
{
    [Tooltip("Cha của các con chó trong scene (DogSpawner/Holder)")]
    [SerializeField] protected Transform _DogHolder;

    [Tooltip("Các lối ra khỏi sân. Con được giao giữ cổng sẽ chạy ra cổng gần player nhất")]
    [SerializeField] protected List<Vector2> _Gates = new List<Vector2>();

    // Chó giữ cổng đứng cách cổng xa hơn chừng này thì gọi nó ra lại
    private const float GATE_KEEP_DISTANCE = 2.5f;
    private const float GATE_CALL_INTERVAL = 0.6f;

    private readonly List<DogObjCtrl> _Dogs = new List<DogObjCtrl>();
    private readonly Dictionary<DogObjCtrl, Vector2> _HomePositions = new Dictionary<DogObjCtrl, Vector2>();
    private readonly HashSet<DogObjCtrl> _AwareDogs = new HashSet<DogObjCtrl>();
    private bool _IsTheft;
    private float _GateTimer;

    public List<DogObjCtrl> Dogs => this._Dogs;

    // Độ khó của nhiệm vụ đang làm, lấy từ MissionSO. Scene không có DogYard thì luôn là 1
    private float _SpeedScale = 1f;
    private float _LeashScale = 1f;
    private float _TheftAlertRange;

    public static float SpeedScale => Instance != null ? Instance._SpeedScale : 1f;
    public static float LeashScale => Instance != null ? Instance._LeashScale : 1f;

    public virtual void SetDifficulty(float speedScale, float leashScale, float theftAlertRange, int maxAttackers, float attackInterval = 0.8f)
    {
        DogPack.MaxAttackers = maxAttackers;
        DogPack.AttackInterval = attackInterval;
        this._TheftAlertRange = theftAlertRange;
        this._SpeedScale = speedScale;
        this._LeashScale = leashScale;
    }

    public bool IsPlayerInside =>
        PlayerCtrl.Instance != null &&
        InputManagerInstance.Instance != null &&
        InputManagerInstance.Instance.CheckInsidePatrolArea(PlayerCtrl.Instance.transform.position);

    protected override void Awake()
    {
        base.Awake();
        this.CollectDogs();
    }

    protected virtual void CollectDogs()
    {
        if (this._Dogs.Count > 0 || this._DogHolder == null) return;

        foreach (Transform child in this._DogHolder)
        {
            DogObjCtrl dog = child.GetComponent<DogObjCtrl>();
            if (dog != null) this._Dogs.Add(dog);
        }
    }

    // =========================================================
    // THẢ CHÓ CANH
    // =========================================================

    /// <summary>
    /// Con nào có trong danh sách thì ra canh đúng chỗ, con còn lại nhốt trong chuồng (tắt đi).
    /// </summary>
    public virtual void SetGuards(List<MissionGuard> guards)
    {
        this.CollectDogs();
        this._IsTheft = false;
        this._HomePositions.Clear();

        foreach (DogObjCtrl dog in this._Dogs)
        {
            MissionGuard guard = guards.Find(x => dog.DogConfig != null && x.Type == dog.DogConfig.DogType);

            if (guard == null)
            {
                dog.gameObject.SetActive(false);
                continue;
            }

            dog.SetPatrolZone(guard.Center, guard.Radius);
            this._HomePositions[dog] = guard.Center;
            this.PlaceDog(dog, guard.Center);
        }
    }

    /// <summary>Đưa cả bầy về đúng chỗ canh, quên hết chuyện vừa đuổi (sau End Game).</summary>
    public virtual void ResetDogs()
    {
        this._IsTheft = false;

        foreach (KeyValuePair<DogObjCtrl, Vector2> pair in this._HomePositions)
            this.PlaceDog(pair.Key, pair.Value);
    }

    // Tắt rồi bật lại để mọi script của chó tự về trạng thái ban đầu (ResetValue trong OnEnable)
    protected virtual void PlaceDog(DogObjCtrl dog, Vector2 position)
    {
        dog.gameObject.SetActive(false);

        dog.DogInputData.ClearTarget();
        dog.DogInputData.ClearAlarm();
        dog.DogInputData.SetMoveTargetPosition(position);
        dog.transform.position = position;

        dog.gameObject.SetActive(true);

        if (dog.AIPath != null) dog.AIPath.Teleport(position);
    }

    // =========================================================
    // CÓ NGƯỜI LẤY ĐỒ
    // =========================================================

    /// <summary>
    /// Player vừa cầm món đồ lên: những con ở đủ gần tỉnh dậy chạy tới, con giữ cổng ra chặn lối.
    /// </summary>
    public virtual void RaiseTheft(Vector2 position)
    {
        this._IsTheft = true;
        this._GateTimer = 0f;
        this._AwareDogs.Clear();

        foreach (DogObjCtrl dog in this._Dogs)
        {
            if (!dog.gameObject.activeInHierarchy) continue;
            if (this._TheftAlertRange > 0f &&
                Vector2.Distance(dog.transform.position, position) > this._TheftAlertRange) continue;

            this._AwareDogs.Add(dog);

            if (dog.DogAbilityBase is DogSleepingAbility sleeping) sleeping.WakeUp();

            if (!this.IsGateGuard(dog)) dog.DogBrain.ReceiveAlert(null, position);
        }
    }

    public virtual void EndTheft() => this._IsTheft = false;

    protected override void OnDisable()
    {
        base.OnDisable();
        DogPack.MaxAttackers = 0;
    }

    protected virtual void Update()
    {
        if (!this._IsTheft || this._Gates.Count == 0) return;

        // Player đã ra khỏi sân: thôi giữ cổng, con nào thấy thì đuổi như thường
        if (!this.IsPlayerInside) return;

        this._GateTimer -= Time.deltaTime;
        if (this._GateTimer > 0f) return;
        this._GateTimer = GATE_CALL_INTERVAL;

        Vector2 gate = this.GetGateNearest(PlayerCtrl.Instance.transform.position);

        foreach (DogObjCtrl dog in this._Dogs)
        {
            if (!this._AwareDogs.Contains(dog) || !dog.gameObject.activeInHierarchy || !this.IsGateGuard(dog)) continue;
            if (((Vector2)dog.transform.position - gate).sqrMagnitude <= GATE_KEEP_DISTANCE * GATE_KEEP_DISTANCE) continue;

            dog.DogBrain.ReceiveAlert(null, gate);
        }
    }

    protected virtual bool IsGateGuard(DogObjCtrl dog) => dog.DogConfig != null && dog.DogConfig.GuardGate;

    public virtual Vector2 GetGateNearest(Vector2 position)
    {
        Vector2 best = position;
        float bestDistance = float.MaxValue;

        foreach (Vector2 gate in this._Gates)
        {
            float distance = (gate - position).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = gate;
        }

        return best;
    }

    // Chọn object trong Scene: chấm vàng là các lối ra
    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        foreach (Vector2 gate in this._Gates) Gizmos.DrawWireSphere(gate, 1f);
    }
}
