using Pathfinding;
using UnityEngine;

/// <summary>
/// Chase có 2 tình huống:
/// - Đuổi Player (có Target): đích = vị trí Player.
/// - Chạy theo Alarm (không có Target, HasAlarm): đích = vị trí Alarm; tới nơi thì ClearAlarm → Search.
/// Bị kẹt (ví dụ cả bầy chắn nhau) thì đi vòng sang một hướng khác rồi quay lại đuổi tiếp.
/// </summary>
public class DogChaseState : DogStateAbstract, IDogState, IDogStuckHandler
{
    public DogState StateType => DogState.Chase;

    // Khoảng cách coi như đã tới vị trí Alarm
    private const float ALARM_REACHED_DISTANCE = 1.5f;

    // Các góc lệch thử khi đi vòng (độ), so với hướng tới mục tiêu
    private static readonly float[] DETOUR_ANGLES = { 60f, 90f, 120f };

    // Dự phòng khi thiếu DogConfigSO
    private const int DEFAULT_MAX_STUCK_RETRIES = 3;
    private const float DEFAULT_DETOUR_DISTANCE = 2f;
    private const float DEFAULT_DETOUR_MAX_TIME = 1.5f;

    [Header("Detour (Debug)")]
    [SerializeField] private bool _IsDetouring;
    [SerializeField] private Vector2 _DetourPoint;

    private float _DetourTimer;
    private int _StuckCount;
    private int _DetourSide = 1;

    // Chó bị tắt giữa lúc đuổi (đưa về chỗ canh sau End Game): rời khỏi bầy, trả lại thông số AIPath
    protected override void OnDisable()
    {
        base.OnDisable();
        if (this.DogObjCtrl != null) this.ExitNewChase();
    }

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType);

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Run);

        this._IsDetouring = false;
        this._StuckCount = 0;
        this._HasSeenTarget = false;
        this._IsHolding = false;

        this.EnterNewChase();
    }

    public void Tick()
    {
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        // Bản mới: khựng lại sủa trước khi đuổi, rồi chạy nước rút
        if (this.TickSpot(inputData)) return;

        // Bản mới: áp sát mà chưa tới lượt vồ thì vây quanh. Player đứng lại thì đứng gầm trước mặt, không đi lòng vòng
        if (!this._IsDetouring && this.IsCircling(inputData.Target))
        {
            if (DogPack.GetSmoothVelocity().sqrMagnitude < HOLD_PLAYER_SPEED * HOLD_PLAYER_SPEED)
            {
                this.TickHold(inputData, inputData.Target);
                return;
            }

            this.StopHold();
            this.TickCircle(inputData, inputData.Target);
            return;
        }

        this.StopHold();
        this.UpdateSprint();

        // Đang đi vòng: giữ đích là điểm vòng
        if (this._IsDetouring && this.ProcessDetour(inputData))
            return;

        Transform target = inputData.Target;

        // Chase Player
        if (target != null)
        {
            this._HasSeenTarget = true;
            Vector2 targetPosition = this.GetPackPosition(target);

            inputData.SetMoveTargetPosition(targetPosition);
            return;
        }

        // Chase theo Alarm: tới nơi thì xoá Alarm,
        // DogBrain sẽ chuyển sang Search quanh vị trí Alarm.
        if (inputData.HasAlarm)
        {
            this._HasSeenTarget = false;
            inputData.SetMoveTargetPosition(this.GetAlarmGoal(inputData));

            // Vị trí Alarm nằm trong khu ruộng: không chạy vào,
            // xoá Alarm → DogBrain chuyển Search (điểm Search đã được lọc ngoài ruộng)
            if (DogPathValidator.IsInsideFarmArea(inputData.AlarmPosition))
            {
                inputData.ClearAlarm();
                return;
            }

            if (this.HasReachedAlarm(inputData))
                inputData.ClearAlarm();
        }
    }

    public void Exit()
    {
        this.ExitNewChase();

        // Đang đi vòng mà rời Chase (mất dấu...): trả đích về mục tiêu thật,
        // để Search lấy đúng tâm tìm kiếm.
        // Bản mới: đích lúc đuổi là điểm chặn đầu hay vòng sườn, cũng phải trả về chỗ thấy player lần cuối
        if (this._IsDetouring || this._HasSeenTarget && this.IsPackDog)
        {
            DogInputData inputData = this.DogObjCtrl.DogInputData;

            inputData.SetMoveTargetPosition(
                inputData.HasAlarm
                    ? inputData.AlarmPosition
                    : inputData.LastSeenPosition);
        }

        this._IsDetouring = false;
    }

    // =========================================================
    // BẢN MỚI: khựng lại sủa, nước rút, phối hợp bầy (bật trong DogConfigSO)
    // =========================================================

    // Vừa ngừng đuổi chưa tới chừng này giây mà thấy lại player thì đuổi luôn, không khựng nữa
    private const float SPOT_AGAIN_TIME = 6f;

    // Áp sát rồi thì con nào cũng lao thẳng vào
    private const float PACK_DIRECT_DISTANCE = 4f;
    private const float PACK_CHECK_INTERVAL = 0.3f;
    private const float PACK_POINT_SPEED = 16f;

    private float _SpotTimer;
    private float _LastChaseTime = -100f;
    private float _OldSlowdownDistance = -1f;
    private float _PackWeight;
    private Vector2 _PackPoint;
    private float _PackCheckTimer;
    private bool _IsPackPointValid;

    protected virtual void EnterNewChase()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        if (config == null) return;

        // AIPath tự hãm lại khi gần tới đích: đang đuổi thì không được hãm
        if (config.SprintSpeed > 0f && this.DogObjCtrl.AIPath != null)
        {
            this._OldSlowdownDistance = this.DogObjCtrl.AIPath.slowdownDistance;
            this.DogObjCtrl.AIPath.slowdownDistance = 0.1f;
        }

        this._PackWeight = 0f;
        this._PackCheckTimer = 0f;
        if (config.UsePackTactic) DogPack.Join(this.DogObjCtrl);

        bool isSpot = config.SpotDelay > 0f &&
                      this.DogObjCtrl.DogInputData.Target != null &&
                      Time.time - this._LastChaseTime > SPOT_AGAIN_TIME;

        this._SpotTimer = 0f;
        if (!isSpot) return;

        this._SpotTimer = config.SpotDelay;
        this.DogObjCtrl.DogInputMovement.ChangeSpeed(0f);

        this.DogObjCtrl.DogModel.Play(this.HasSpecial(DogSpecialMoment.OnSpot)
            ? DogAnimationState.Special
            : DogAnimationState.Idle);
    }

    protected virtual void ExitNewChase()
    {
        this._LastChaseTime = Time.time;
        this._SpotTimer = 0f;

        DogPack.Leave(this.DogObjCtrl);

        if (this._OldSlowdownDistance < 0f || this.DogObjCtrl.AIPath == null) return;

        this.DogObjCtrl.AIPath.slowdownDistance = this._OldSlowdownDistance;
        this._OldSlowdownDistance = -1f;
    }

    /// <summary>Đang khựng lại sủa thì trả về true.</summary>
    protected virtual bool TickSpot(DogInputData inputData)
    {
        if (this._SpotTimer <= 0f) return false;

        this._SpotTimer -= Time.deltaTime;

        inputData.SetMoveTargetPosition(this.DogObjCtrl.transform.position);
        if (inputData.Target != null) this.DogObjCtrl.DogModel.FaceTo(inputData.Target.position);

        if (this._SpotTimer > 0f) return true;

        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(this.StateType);
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
        return false;
    }

    protected virtual void UpdateSprint()
    {
        if (!this.DogObjCtrl.DogInputMovement.HasSprint) return;

        // Đang nhảy qua dép, chuối: tốc độ do DogJumpingAbility quyết định
        if (this.DogObjCtrl.DogAbilityBase is DogJumpingAbility jumping && jumping.IsActive) return;

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(this.DogObjCtrl.DogInputMovement.GetChaseSpeed());
    }

    // =========================================================
    // VÂY QUANH: đã áp sát mà chưa tới lượt vồ thì chạy vòng ngoài, chừa lối trước mặt player
    // =========================================================

    private const float CIRCLE_ENTER_DISTANCE = 0.7f;
    private const float CIRCLE_LEAD_ANGLE = 40f;
    private const float CIRCLE_FRONT_ANGLE = 75f;
    private const float CIRCLE_AHEAD = 1.8f;
    private const float CIRCLE_SPREAD_ANGLE = 40f;
    private const float CIRCLE_CHECK_TIME = 0.5f;
    private const float CIRCLE_CHECK_MOVE = 0.3f;

    private int _CircleSide = 1;
    private float _CircleCheckTimer;
    private Vector2 _CircleCheckPosition;
    private float _CircleStillTime = -1f;

    /// <summary>Tới lượt vồ thì lao thẳng vào, chưa tới lượt mà đã ở gần thì vây.</summary>
    protected virtual bool IsCircling(Transform target)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        if (target == null || config == null || config.CircleRadius <= 0f || DogPack.MaxAttackers <= 0) return false;
        if (this.DogObjCtrl.DogAbilityBase is DogJumpingAbility jumping && jumping.IsActive) return false;
        if (DogPack.CanAttack(this.DogObjCtrl)) return false;

        float distance = Vector2.Distance(this.DogObjCtrl.transform.position, target.position);
        return distance <= config.CircleRadius + CIRCLE_ENTER_DISTANCE;
    }

    protected virtual void TickCircle(DogInputData inputData, Transform target)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        Vector2 dog = this.DogObjCtrl.transform.position;
        Vector2 player = target.position;
        Vector2 velocity = DogPack.GetSmoothVelocity();
        Vector2 from = dog - player;
        float playerSpeed = velocity.magnitude;
        float angle = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg;

        if (playerSpeed > 1f)
        {
            // Player đang chạy: kèm hai bên và phía sau, không đứng chắn trước mặt
            float heading = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(heading, angle);
            if (Mathf.Abs(delta) < CIRCLE_FRONT_ANGLE) angle = heading + (delta >= 0f ? 1f : -1f) * CIRCLE_FRONT_ANGLE;
            angle += DogPack.GetSpreadAngle(this.DogObjCtrl, player, CIRCLE_SPREAD_ANGLE);
        }
        else
        {
            this.ChooseCircleSide(from);
            this.CheckCircleSide(dog);
            angle += this._CircleSide * CIRCLE_LEAD_ANGLE;
        }

        angle *= Mathf.Deg2Rad;
        Vector2 point = player + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * config.CircleRadius + velocity * 0.2f;

        float speed = config.CircleSpeed;

        if (playerSpeed > 1f)
        {
            // Tụt lại sau điểm vây thì chạy nhanh hơn player, vượt lên trước thì chạy chậm lại.
            // Đích đặt xa hơn về phía trước, vì AIPath coi như tới nơi khi còn cách đích 1 unit và sẽ dừng
            Vector2 forward = velocity / playerSpeed;
            float behind = Vector2.Dot(point - dog, forward);

            float slowest = Mathf.Max(config.CircleSpeed, playerSpeed * 0.5f);
            speed = Mathf.Clamp(playerSpeed + behind * 2.5f, slowest, Mathf.Max(slowest, this.DogObjCtrl.DogInputMovement.GetChaseSpeed()));
            point += forward * CIRCLE_AHEAD;
        }

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(speed);
        inputData.SetMoveTargetPosition(point);
    }

    // =========================================================
    // CHỜ LƯỢT khi player đứng lại: chắn trước mặt, nhe răng gầm
    // =========================================================

    private const float HOLD_PLAYER_SPEED = 1f;
    private const float HOLD_GROWL_TIME = 0.5f;
    private const float HOLD_GROWL_CLIP = 0.11f;     // khung gầm ở đầu clip Attack

    private bool _IsHolding;
    private bool _HasSeenTarget;
    private float _NextHoldTime;

    protected bool IsPackDog => this.DogObjCtrl.DogConfig != null && this.DogObjCtrl.DogConfig.UsePackTactic;

    protected virtual void TickHold(DogInputData inputData, Transform target)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        Vector2 dog = this.DogObjCtrl.transform.position;

        // Còn xa hơn vòng vây thì vào thêm
        if (Vector2.Distance(dog, target.position) > config.CircleRadius)
        {
            this.StopHold();
            this.DogObjCtrl.DogInputMovement.ChangeSpeed(this.DogObjCtrl.DogInputMovement.GetChaseSpeed());
            inputData.SetMoveTargetPosition(target.position);
            return;
        }

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(0f);
        inputData.SetMoveTargetPosition(dog);
        this.DogObjCtrl.DogModel.FaceTo(target.position);

        if (this._IsHolding && Time.time < this._NextHoldTime) return;

        this._IsHolding = true;
        this._NextHoldTime = Time.time + HOLD_GROWL_TIME;
        this.DogObjCtrl.DogModel.PlaySegment(DogAnimationState.Attack, 0f, HOLD_GROWL_CLIP, HOLD_GROWL_TIME);
    }

    protected virtual void StopHold()
    {
        if (!this._IsHolding) return;

        this._IsHolding = false;
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
    }

    // Nghe báo động thì cả bầy chạy tới cùng một chỗ: mỗi con nhắm lệch một chút, không chen nhau rồi kẹt ở đó
    protected virtual Vector2 GetAlarmGoal(DogInputData inputData)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        if (config == null || config.SeparateRadius <= 0f) return inputData.AlarmPosition;

        Vector2 goal = inputData.AlarmPosition + DogPack.GetGatherOffset(this.DogObjCtrl, config.SeparateRadius);

        return this.DogObjCtrl.DogPathValidator != null &&
               this.DogObjCtrl.DogPathValidator.TryGetValidDestination(goal, out Vector2 point)
            ? point
            : inputData.AlarmPosition;
    }

    // Bắt đầu vòng thì vòng tiếp theo chiều đang chạy, không khựng lại quay đầu
    protected virtual void ChooseCircleSide(Vector2 from)
    {
        bool isStart = Time.time - this._CircleStillTime > 0.2f;
        this._CircleStillTime = Time.time;
        if (!isStart) return;

        Vector2 move = this.DogObjCtrl.AIPath.desiredVelocity;
        if (move.sqrMagnitude > 1f) this._CircleSide = from.x * move.y - from.y * move.x >= 0f ? 1 : -1;

        this._CircleCheckTimer = CIRCLE_CHECK_TIME;
        this._CircleCheckPosition = this.DogObjCtrl.transform.position;
    }

    // Đang vòng mà vướng tường hay vướng con khác thì vòng ngược lại
    protected virtual void CheckCircleSide(Vector2 position)
    {
        this._CircleCheckTimer -= Time.deltaTime;
        if (this._CircleCheckTimer > 0f) return;

        if ((position - this._CircleCheckPosition).sqrMagnitude < CIRCLE_CHECK_MOVE * CIRCLE_CHECK_MOVE) this._CircleSide = -this._CircleSide;

        this._CircleCheckTimer = CIRCLE_CHECK_TIME;
        this._CircleCheckPosition = position;
    }

    /// <summary>
    /// Đích đuổi theo vai trong bầy (đuổi thẳng, chặn đầu, vòng sang bên). Không bật phối hợp thì là chỗ player.
    /// Đích trượt dần từ player ra điểm chặn, không nhảy cóc, để bộ đo kẹt vẫn làm việc đúng.
    /// </summary>
    protected virtual Vector2 GetPackPosition(Transform target)
    {
        Vector2 position = target.position;
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        if (config == null || !config.UsePackTactic) return position;

        Vector2 packPoint = DogPack.GetChasePoint(this.DogObjCtrl, target);
        float distance = Vector2.Distance(this.DogObjCtrl.transform.position, position);

        this._PackCheckTimer -= Time.deltaTime;
        if (this._PackCheckTimer <= 0f)
        {
            this._PackCheckTimer = PACK_CHECK_INTERVAL;
            this._IsPackPointValid = this.DogObjCtrl.DogPathValidator != null &&
                                     this.DogObjCtrl.DogPathValidator.TryGetValidDestination(packPoint, out _);
        }

        bool isUse = this._IsPackPointValid && distance > PACK_DIRECT_DISTANCE;
        // Đổi vai thì điểm chặn trượt sang chỗ mới chứ không nhảy, chó khỏi lắc qua lắc lại
        this._PackPoint = this._PackWeight <= 0f
            ? packPoint
            : Vector2.MoveTowards(this._PackPoint, packPoint, PACK_POINT_SPEED * Time.deltaTime);

        this._PackWeight = Mathf.MoveTowards(this._PackWeight, isUse ? 1f : 0f, Time.deltaTime * 3f);

        return Vector2.Lerp(position, this._PackPoint, this._PackWeight);
    }

    // =========================================================
    // STUCK
    // =========================================================

    public void OnStuck()
    {
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        bool isChasingPlayer = inputData.Target != null;
        bool isChasingAlarm = !isChasingPlayer && inputData.HasAlarm;

        if (!isChasingPlayer && !isChasingAlarm) return;

        this._StuckCount++;

        if (this._StuckCount <= this.GetMaxStuckRetries() &&
            this.TryStartDetour(inputData))
        {
            return;
        }

        // Hết lượt thử đi vòng
        this._IsDetouring = false;
        this._StuckCount = 0;

        // Alarm: coi như đã tới nơi → DogBrain chuyển Search quanh vị trí Alarm
        if (isChasingAlarm)
        {
            inputData.SetMoveTargetPosition(inputData.AlarmPosition);
            inputData.ClearAlarm();
        }

        // Player: đuổi thẳng tiếp, lần kẹt sau lại thử đi vòng.
    }

    /// <summary>
    /// Thử các hướng lệch ±60°, ±90°, ±120° so với hướng tới mục tiêu,
    /// luân phiên ưu tiên trái/phải giữa các lần kẹt.
    /// </summary>
    protected virtual bool TryStartDetour(DogInputData inputData)
    {
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator == null) return false;

        Vector2 dogPosition = this.DogObjCtrl.transform.position;

        Vector2 goal = inputData.Target != null
            ? (Vector2)inputData.Target.position
            : inputData.AlarmPosition;

        Vector2 direction = goal - dogPosition;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        direction.Normalize();

        float detourDistance = this.GetDetourDistance();

        this._DetourSide = -this._DetourSide;

        foreach (float angle in DETOUR_ANGLES)
        {
            for (int s = 0; s < 2; s++)
            {
                int side = s == 0 ? this._DetourSide : -this._DetourSide;

                Vector2 detourDirection =
                    Quaternion.Euler(0f, 0f, angle * side) * direction;

                Vector2 candidate =
                    dogPosition + detourDirection * detourDistance;

                if (!validator.TryGetValidDestination(candidate, out Vector2 point))
                    continue;

                validator.SetDestination(point);

                this._DetourPoint = point;
                this._DetourTimer = 0f;
                this._IsDetouring = true;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Trả về true khi vẫn đang đi vòng.
    /// </summary>
    protected virtual bool ProcessDetour(DogInputData inputData)
    {
        // Không còn mục tiêu nào để đuổi
        if (inputData.Target == null && !inputData.HasAlarm)
        {
            this._IsDetouring = false;
            return false;
        }

        this._DetourTimer += Time.deltaTime;

        AIPath aiPath = this.DogObjCtrl.AIPath;

        bool reached =
            aiPath != null &&
            !aiPath.pathPending &&
            aiPath.reachedDestination;

        if (reached)
        {
            // Đi vòng thành công: cho phép thử lại từ đầu ở lần kẹt sau
            this._IsDetouring = false;
            this._StuckCount = 0;
            return false;
        }

        if (this._DetourTimer >= this.GetDetourMaxTime())
        {
            this._IsDetouring = false;
            return false;
        }

        inputData.SetMoveTargetPosition(this._DetourPoint);
        return true;
    }

    protected virtual bool HasReachedAlarm(DogInputData inputData)
    {
        AIPath aiPath = this.DogObjCtrl.AIPath;

        if (aiPath == null || aiPath.pathPending) return false;

        // AIPath phải đang nhắm tới vị trí Alarm hiện tại
        // (destination được cập nhật ở FixedUpdate, tránh dùng kết quả của đích cũ)
        Vector2 destination = aiPath.destination;

        if ((destination - inputData.MoveTargetPosition).sqrMagnitude > 0.01f)
            return false;

        if (aiPath.reachedDestination) return true;

        // Vị trí Alarm hơi lệch khỏi vùng đi được (AIPath không tới đúng đích):
        // chấp nhận khi chó đã ở đủ gần vị trí Alarm.
        Vector2 dogPosition = this.DogObjCtrl.transform.position;

        return (dogPosition - inputData.AlarmPosition).sqrMagnitude
               <= ALARM_REACHED_DISTANCE * ALARM_REACHED_DISTANCE;
    }

    // =========================================================
    // CONFIG
    // =========================================================

    protected int GetMaxStuckRetries()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        return config != null ? config.MaxStuckRetries : DEFAULT_MAX_STUCK_RETRIES;
    }

    protected float GetDetourDistance()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        return config != null ? config.DetourDistance : DEFAULT_DETOUR_DISTANCE;
    }

    protected float GetDetourMaxTime()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        return config != null ? config.DetourMaxTime : DEFAULT_DETOUR_MAX_TIME;
    }
}
