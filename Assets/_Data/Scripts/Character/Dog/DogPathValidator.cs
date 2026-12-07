
using UnityEngine;
using Pathfinding;

public class DogPathValidator : DogCtrlAbstract
{

    [Header("Validation")]
    [SerializeField] private float _MaxNearestDistance = 1.5f;

    private NNConstraint _WalkableConstraint;

    protected override void Awake()
    {
        base.Awake();

        this._WalkableConstraint = new NNConstraint
        {
            constrainWalkability = true,
            walkable = true
        };
    }

    // =========================================
    // FARM AREA
    // =========================================

    /// <summary>
    /// Mọi điểm đến (và vị trí sinh) của chó phải nằm ngoài khu ruộng.
    /// </summary>
    public static bool IsInsideFarmArea(Vector2 position)
    {
        return FarmingPlantManager.Instance != null &&
               FarmingPlantManager.Instance.CheckInsideFarmArea(position);
    }

    // =========================================
    // SPAWNER
    // =========================================

    public static bool TryGetWalkablePoint(
    Vector2 candidate,
    float maxNearestDistance,
    out Vector2 validPosition)
    {
        validPosition = Vector2.zero;

        if (AstarPath.active == null)
            return false;

        NNConstraint constraint = new NNConstraint
        {
            constrainWalkability = true,
            walkable = true
        };

        NNInfo nearestInfo = AstarPath.active.GetNearest(
            (Vector3)candidate,
            constraint
        );

        if (nearestInfo.node == null)
            return false;

        if (!nearestInfo.node.Walkable)
            return false;

        Vector2 nearestPosition = nearestInfo.position;

        float distance = Vector2.Distance(
            candidate,
            nearestPosition
        );

        if (distance > maxNearestDistance)
            return false;

        // Không sinh chó trong khu ruộng
        if (IsInsideFarmArea(nearestPosition))
            return false;

        validPosition = nearestPosition;

        return true;
    }

    // =========================================
    // DOG DESTINATION
    // =========================================

    /// <summary>
    /// Chỉ kiểm tra: điểm có đi tới được không.
    /// Hợp lệ thì trả về điểm đã nắn về node đi được gần nhất, chưa gán gì.
    /// </summary>
    public bool TryGetValidDestination(Vector2 candidate, out Vector2 validPosition)
    {
        validPosition = Vector2.zero;

        if (this.DogObjCtrl == null)
            return false;

        if (AstarPath.active == null)
            return false;

        Vector3 dogPosition =
            this.DogObjCtrl.transform.position;

        NNInfo startInfo = AstarPath.active.GetNearest(
            dogPosition,
            this._WalkableConstraint
        );

        NNInfo targetInfo = AstarPath.active.GetNearest(
            (Vector3)candidate,
            this._WalkableConstraint
        );

        if (startInfo.node == null || targetInfo.node == null)
            return false;

        if (!startInfo.node.Walkable || !targetInfo.node.Walkable)
            return false;

        Vector2 nearestPosition = targetInfo.position;

        float distance = Vector2.Distance(
            candidate,
            nearestPosition
        );

        // Điểm nằm sâu trong vật cản
        if (distance > this._MaxNearestDistance)
            return false;

        // Điểm đến (sau khi nắn) không được nằm trong khu ruộng
        if (IsInsideFarmArea(nearestPosition))
            return false;

        // Kiểm tra khả năng kết nối giữa node hiện tại và node đích.
        if (!PathUtilities.IsPathPossible(
            startInfo.node,
            targetInfo.node))
        {
            return false;
        }

        validPosition = nearestPosition;
        return true;
    }

    /// <summary>
    /// Gán đích cho DogInputData và giao ngay cho AIPath
    /// (không đợi FixedUpdate của DogMovementNavigation,
    /// tránh reachedDestination còn tính theo đích cũ ở frame kế tiếp).
    /// </summary>
    public void SetDestination(Vector2 position)
    {
        if (this.DogObjCtrl == null)
            return;

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(position);

        if (this.DogObjCtrl.AIPath != null)
            this.DogObjCtrl.AIPath.destination = position;
    }

    /// <summary>
    /// Kiểm tra rồi gán đích nếu hợp lệ.
    /// </summary>
    public bool TrySetDestination(Vector2 candidate)
    {
        if (!this.TryGetValidDestination(candidate, out Vector2 validPosition))
            return false;

        this.SetDestination(validPosition);
        return true;
    }
}
