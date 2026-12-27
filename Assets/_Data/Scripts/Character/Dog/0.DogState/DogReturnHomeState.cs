using Pathfinding;
using UnityEngine;

/// <summary>
/// ReturnHome: quay về nhà (trong PatrolArea).
/// Bị kẹt giữa đường (góc rào, gốc cây) thì đi vòng qua một điểm gần đó rồi về tiếp;
/// vẫn kẹt thì đổi sang điểm hợp lệ khác trong PatrolArea quanh nhà, bán kính nới dần, không bỏ cuộc.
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

    // Thời gian tối đa cho một lần đi vòng. Đi bộ về nhà chậm nên cần lâu hơn lúc đuổi
    private const float DETOUR_MAX_TIME = 4f;

    private Vector2 _HomePosition;
    private int _StuckRetryCount;

    // Đang đi vòng: đích tạm là điểm vòng, chưa phải nhà
    private bool _IsDetouring;
    public bool IsDetouring => this._IsDetouring;

    private float _DetourTimer;
    private Vector2 _HomeDestination;
    private Vector2 _DetourPoint;

    // Bản mới: cách nhà chừng này thì chậm lại đi bộ
    private const float WALK_HOME_SPEED = 2.6f;
    private const float WALK_HOME_DISTANCE = 6f;
    private bool _IsTrotting;

    // Mắt chó vẫn ghi chỗ player vào đích đi tới. Đang về nhà thì phải giữ đích là nhà,
    // không thì chó "về nhà" mà lại chạy tới chỗ player rồi đứng luôn ở đó
    protected virtual void KeepDestination()
    {
        Vector2 goal = this._IsDetouring ? this._DetourPoint : this._HomeDestination;

        if ((this.DogObjCtrl.DogInputData.MoveTargetPosition - goal).sqrMagnitude > 0.01f)
            this.SetDestination(goal);
    }

    protected virtual void SlowDownNearHome()
    {
        if (!this._IsTrotting) return;

        float distance = Vector2.Distance(this.DogObjCtrl.transform.position, this._HomeDestination);
        if (distance > WALK_HOME_DISTANCE) return;

        this._IsTrotting = false;
        this.DogObjCtrl.DogInputMovement.ChangeSpeed(WALK_HOME_SPEED);
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Walk);
    }

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType);

        // Bản mới: còn xa thì chạy về, gần tới nơi mới đi thong thả
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        this._IsTrotting = config != null && config.SyncAnimation && config.SpeedReturnHome > WALK_HOME_SPEED;

        this.DogObjCtrl.DogModel.Play(
            this._IsTrotting ? DogAnimationState.Run : DogAnimationState.Walk);

        this.DogObjCtrl.DogInputData.ClearTarget();

        this._StuckRetryCount = 0;
        this._IsDetouring = false;
        this._HomePosition = this.GetHomePosition();
        this._HomeDestination = this._HomePosition;

        // Điểm nhà hợp lệ thì đi tới điểm đã nắn; không thì đi thẳng tới (như cũ)
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator != null &&
            validator.TryGetValidDestination(this._HomePosition, out Vector2 validHome))
        {
            this._HomeDestination = validHome;
            validator.SetDestination(validHome);
            return;
        }

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(
            this._HomePosition);
    }

    public void Tick()
    {
        this.KeepDestination();
        this.SlowDownNearHome();

        if (!this._IsDetouring) return;

        this._DetourTimer += Time.deltaTime;

        AIPath aiPath = this.DogObjCtrl.AIPath;

        bool isReached =
            aiPath != null &&
            !aiPath.pathPending &&
            aiPath.reachedDestination;

        if (!isReached && this._DetourTimer < DETOUR_MAX_TIME) return;

        // Đi vòng xong: về nhà tiếp
        this._IsDetouring = false;
        this.SetDestination(this._HomeDestination);
    }

    public void Exit()
    {
        this._IsDetouring = false;
    }

    public void OnStuck()
    {
        this._StuckRetryCount++;

        // Kẹt lần lẻ: tránh vật cản trước mặt. Kẹt lần chẵn: đổi hẳn điểm về
        if (this._StuckRetryCount % 2 == 1 && this.TryStartDetour()) return;

        this._IsDetouring = false;
        this.FindOtherHomePoint();
    }

    protected virtual void SetDestination(Vector2 position)
    {
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator != null)
        {
            validator.SetDestination(position);
            return;
        }

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(position);
    }

    // Lùi ra một điểm đi được quanh chỗ đang kẹt, để bộ tìm đường tính lại từ vị trí thoáng hơn
    protected virtual bool TryStartDetour()
    {
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator == null) return false;

        DogConfigSO config = this.DogObjCtrl.DogConfig;

        float distance = config != null
            ? config.DetourDistance
            : DEFAULT_DETOUR_DISTANCE;

        Vector2 dogPosition = this.DogObjCtrl.transform.position;
        float startAngle = Random.Range(0f, 360f);

        for (int i = 0; i < MAX_ALTERNATIVE_ATTEMPTS; i++)
        {
            Vector2 direction = Quaternion.Euler(
                0f, 0f, startAngle + 360f / MAX_ALTERNATIVE_ATTEMPTS * i) * Vector2.right;

            if (!validator.TryGetValidDestination(dogPosition + direction * distance, out Vector2 point))
                continue;

            // Điểm sau khi nắn lại nằm ngay chỗ đang kẹt thì không có ích
            if ((point - dogPosition).sqrMagnitude < 1f) continue;

            this._DetourTimer = 0f;
            this._DetourPoint = point;
            this._IsDetouring = true;

            validator.SetDestination(point);
            return true;
        }

        return false;
    }

    // Tìm điểm khác trong PatrolArea quanh nhà, mỗi lần kẹt nới rộng bán kính
    protected virtual void FindOtherHomePoint()
    {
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

            this._HomeDestination = point;
            validator.SetDestination(point);
            return;
        }

        // Không tìm được: giữ điểm về cũ, lần kẹt sau thử với bán kính lớn hơn.
        this.SetDestination(this._HomeDestination);
    }

    // Ưu tiên cổng sân (giữa đỉnh 1 và 2 của PatrolArea). Tuỳ hình dạng sân, điểm đó có thể rơi vào tường rào:
    // khi ấy chọn một điểm đi được bất kỳ trong sân, nếu không cả đàn sẽ đứng ngoài tường mãi.
    protected virtual Vector2 GetHomePosition()
    {
        // Bản mới: con có chỗ canh riêng thì về đúng chỗ đó
        if (this.DogObjCtrl.PatrolRadius > 0f && this.IsValidHome(this.DogObjCtrl.PatrolCenter))
            return this.DogObjCtrl.PatrolCenter;

        InputManagerInstance patrolArea = InputManagerInstance.Instance;

        Vector2 gate =
            0.5f * (
                patrolArea.PatrolArea.points[1] +
                patrolArea.PatrolArea.points[2]
            ) + new Vector2(0, 2);

        if (this.IsValidHome(gate)) return gate;

        for (int i = 0; i < MAX_ALTERNATIVE_ATTEMPTS; i++)
        {
            if (!patrolArea.TryGetRandomPointInPatrolArea(out Vector2 candidate)) break;

            if (this.IsValidHome(candidate)) return candidate;
        }

        return gate;
    }

    protected virtual bool IsValidHome(Vector2 position)
    {
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        return validator != null &&
               validator.TryGetValidDestination(position, out Vector2 point) &&
               InputManagerInstance.Instance.CheckInsidePatrolArea(point);
    }
}
