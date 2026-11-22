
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

        validPosition = nearestPosition;

        return true;
    }

    // =========================================
    // DOG DESTINATION
    // =========================================

    public bool TrySetDestination(Vector2 candidate)
    {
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

        if (distance > this._MaxNearestDistance)
            return false;

        // Kiểm tra khả năng kết nối giữa node hiện tại và node đích.
        if (!PathUtilities.IsPathPossible(
            startInfo.node,
            targetInfo.node))
        {
            return false;
        }

        // Chỉ cập nhật destination khi tất cả điều kiện hợp lệ.
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(
            nearestPosition
        );

        return true;
    }
}
