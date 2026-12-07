using UnityEngine;

/// <summary>
/// ReturnHome: quay về nhà (trong PatrolArea).
/// Bị kẹt thì tìm điểm hợp lệ khác trong PatrolArea quanh nhà, bán kính nới dần, không bỏ cuộc.
/// </summary>
public class DogReturnHomeState : DogStateAbstract, IDogState, IDogStuckHandler
{
    public DogState StateType => DogState.ReturnHome;

    // Số điểm thử mỗi lần kẹt
    private const int MAX_ALTERNATIVE_ATTEMPTS = 10;

    // Bán kính tìm điểm thay thế tối đa
    private const float MAX_ALTERNATIVE_RADIUS = 10f;

    // Dự phòng khi thiếu DogConfigSO
    private const float DEFAULT_DETOUR_DISTANCE = 2f;

    private Vector2 _HomePosition;
    private int _StuckRetryCount;

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType);

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Walk);

        this.DogObjCtrl.DogInputData.ClearTarget();

        this._StuckRetryCount = 0;
        this._HomePosition = this.GetHomePosition();

        // Điểm nhà hợp lệ thì đi tới điểm đã nắn; không thì đi thẳng tới (như cũ)
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator != null &&
            validator.TryGetValidDestination(this._HomePosition, out Vector2 validHome))
        {
            validator.SetDestination(validHome);
            return;
        }

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(
            this._HomePosition);
    }

    public void Tick()
    {

    }

    public void Exit()
    {

    }

    // Bị kẹt: tìm điểm khác trong PatrolArea quanh nhà, mỗi lần kẹt nới rộng bán kính
    public void OnStuck()
    {
        this._StuckRetryCount++;

        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;
        InputManagerInstance patrolArea = InputManagerInstance.Instance;

        if (validator == null || patrolArea == null) return;

        DogConfigSO config = this.DogObjCtrl.DogConfig;

        float step = config != null
            ? config.DetourDistance
            : DEFAULT_DETOUR_DISTANCE;

        float radius = Mathf.Min(
            step * this._StuckRetryCount,
            MAX_ALTERNATIVE_RADIUS);

        for (int i = 0; i < MAX_ALTERNATIVE_ATTEMPTS; i++)
        {
            Vector2 candidate =
                this._HomePosition +
                Random.insideUnitCircle * radius;

            if (!validator.TryGetValidDestination(candidate, out Vector2 point))
                continue;

            // Mục đích là vào lại PatrolArea
            if (!patrolArea.CheckInsidePatrolArea(point))
                continue;

            validator.SetDestination(point);
            return;
        }

        // Không tìm được: giữ đích cũ, lần kẹt sau thử với bán kính lớn hơn.
    }

    protected virtual Vector2 GetHomePosition()
    {
        return
            0.5f * (
                InputManagerInstance.Instance.PatrolArea.points[1] +
                InputManagerInstance.Instance.PatrolArea.points[2]
            ) + new Vector2(0, 2);
    }
}
