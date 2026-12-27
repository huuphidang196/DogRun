using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phân vai cho bầy chó đang cùng đuổi: con gần player nhất đuổi thẳng, con thứ hai chạy đón đầu,
/// các con sau vòng sang hai bên. Nhờ vậy cả bầy không dồn thành một hàng sau lưng player.
/// Vồ cũng theo lượt: cùng lúc chỉ vài con được vồ, các con khác chạy kèm chờ tới lượt, nên né giỏi thì vẫn thoát được cả bầy.
/// </summary>
public static class DogPack
{
    private const float MIN_LEAD_TIME = 0.35f;
    private const float MAX_LEAD_TIME = 1.3f;
    private const float FLANK_DISTANCE = 3.2f;

    private static readonly List<DogObjCtrl> _Chasers = new List<DogObjCtrl>();
    public static int ChaserCount => _Chasers.Count;

    public static void Join(DogObjCtrl dog)
    {
        if (dog != null && !_Chasers.Contains(dog)) _Chasers.Add(dog);
    }

    public static void Leave(DogObjCtrl dog) => _Chasers.Remove(dog);

    public static Vector2 GetChasePoint(DogObjCtrl dog, Transform target)
    {
        Vector2 position = target.position;
        UpdateRoles(position);

        int rank = _Order.IndexOf(dog);
        if (rank <= 0) return position;

        Vector2 velocity = GetSmoothVelocity();
        float distance = Vector2.Distance(dog.transform.position, position);
        float speed = Mathf.Max(1f, dog.DogInputMovement.GetChaseSpeed());
        float lead = Mathf.Clamp(distance / speed, MIN_LEAD_TIME, MAX_LEAD_TIME);
        Vector2 ahead = position + velocity * lead;

        if (rank == 1) return ahead;

        Vector2 side = new Vector2(-_Heading.y, _Heading.x) * (_Sides.TryGetValue(dog, out float sign) ? sign : 1f);

        return position + velocity * lead * 0.6f + side * FLANK_DISTANCE;
    }

    /// <summary>Các con đang vây player tự giãn ra: trả về góc cần lệch để không chen vào con bên cạnh.</summary>
    public static float GetSpreadAngle(DogObjCtrl dog, Vector2 player, float spread)
    {
        Vector2 own = (Vector2)dog.transform.position - player;
        float push = 0f;

        foreach (DogObjCtrl other in _Chasers)
        {
            if (other == null || other == dog) continue;

            Vector2 from = (Vector2)other.transform.position - player;
            if (from.sqrMagnitude > 25f) continue;

            float delta = Vector2.SignedAngle(from, own);
            if (Mathf.Abs(delta) >= spread) continue;

            // Hai con trùng góc thì con đứng trước trong danh sách nhường sang một bên
            float side = Mathf.Abs(delta) > 0.5f ? Mathf.Sign(delta) : _Chasers.IndexOf(dog) < _Chasers.IndexOf(other) ? 1f : -1f;
            push += side * (spread - Mathf.Abs(delta));
        }

        return Mathf.Clamp(push, -spread, spread);
    }

    // =========================================================
    // CHIA VAI
    // =========================================================

    // Chia vai xong thì giữ ít nhất chừng này giây. Chia lại từng khung hình thì hai con cách đều player
    // cứ đổi vai cho nhau, đích nhảy từ trái sang phải và chó chạy lắc lư, do dự
    private const float ROLE_TIME = 0.7f;
    // Con đang đuổi thẳng được ưu tiên giữ vai, con khác phải gần hơn chừng này mới giành được
    private const float ROLE_KEEP_DISTANCE = 1.2f;
    // Hướng chạy của player được làm mượt trong chừng này giây, player lách nhẹ thì điểm đón đầu không lật ngay
    private const float HEADING_TIME = 0.22f;

    // Con đầu tiên đuổi thẳng, con thứ hai đón đầu, các con sau vòng sang bên
    private static readonly List<DogObjCtrl> _Order = new List<DogObjCtrl>();
    private static readonly Dictionary<DogObjCtrl, float> _Sides = new Dictionary<DogObjCtrl, float>();
    private static float _NextRoleTime;
    private static int _RoleCount;

    private static Vector2 _Velocity;
    private static Vector2 _Heading = Vector2.right;
    private static int _HeadingFrame = -1;

    private static void UpdateRoles(Vector2 player)
    {
        if (Time.time < _NextRoleTime && _RoleCount == _Chasers.Count) return;

        for (int i = _Chasers.Count - 1; i >= 0; i--)
            if (_Chasers[i] == null) _Chasers.RemoveAt(i);

        _NextRoleTime = Time.time + ROLE_TIME;
        _RoleCount = _Chasers.Count;

        DogObjCtrl first = _Order.Count > 0 ? _Order[0] : null;
        _Order.Clear();
        _Order.AddRange(_Chasers);
        _Order.Sort((a, b) => GetRoleDistance(a, player, first).CompareTo(GetRoleDistance(b, player, first)));

        // Đang ở bên nào của player thì vòng bên đó, khỏi chạy cắt ngang. Hai con liền nhau trùng bên thì con sau sang bên kia
        GetSmoothVelocity();
        float taken = 0f;

        for (int i = 2; i < _Order.Count; i++)
        {
            Vector2 from = (Vector2)_Order[i].transform.position - player;
            float side = _Heading.x * from.y - _Heading.y * from.x >= 0f ? 1f : -1f;

            if (side == taken) side = -side;
            taken = side;
            _Sides[_Order[i]] = side;
        }
    }

    private static float GetRoleDistance(DogObjCtrl dog, Vector2 player, DogObjCtrl first) =>
        Vector2.Distance(dog.transform.position, player) - (dog == first ? ROLE_KEEP_DISTANCE : 0f);

    /// <summary>Vận tốc của player đã làm mượt, dùng để đón đầu và vây.</summary>
    public static Vector2 GetSmoothVelocity()
    {
        if (_HeadingFrame == Time.frameCount) return _Velocity;

        // Lâu rồi không con nào đuổi thì lấy luôn hướng hiện tại
        bool isFresh = Time.frameCount - _HeadingFrame > 5;
        _HeadingFrame = Time.frameCount;

        _Velocity = isFresh
            ? GetPlayerVelocity()
            : Vector2.Lerp(_Velocity, GetPlayerVelocity(), 1f - Mathf.Exp(-Time.deltaTime / HEADING_TIME));

        if (_Velocity.sqrMagnitude > 1f) _Heading = _Velocity.normalized;
        return _Velocity;
    }

    public static Vector2 GetPlayerVelocity()
    {
        PlayerCtrl player = PlayerCtrl.Instance;

        return player != null && player.ObjMovement != null && player.ObjMovement.Rigidbody2D != null
            ? player.ObjMovement.Rigidbody2D.velocity
            : Vector2.zero;
    }

    // =========================================================
    // KHÔNG HÚC VÀO NHAU
    // =========================================================

    // Thân chó dài theo chiều ngang: đứng cạnh nhau theo chiều ngang cần rộng hơn chiều dọc
    private const float BODY_RATIO = 0.6f;

    private static readonly List<DogObjCtrl> _Dogs = new List<DogObjCtrl>();

    /// <summary>Con chó vào sân: từ đây nó và các con đang có mặt không chặn cứng nhau nữa (vẫn va vào tường, nhà, player).</summary>
    public static void Enter(DogObjCtrl dog)
    {
        if (dog == null || _Dogs.Contains(dog)) return;

        Collider2D own = dog.GetComponent<Collider2D>();

        for (int i = _Dogs.Count - 1; i >= 0; i--)
        {
            if (_Dogs[i] == null)
            {
                _Dogs.RemoveAt(i);
                continue;
            }

            Collider2D other = _Dogs[i].GetComponent<Collider2D>();
            if (own != null && other != null) Physics2D.IgnoreCollision(own, other, true);
        }

        _Dogs.Add(dog);
    }

    public static void Exit(DogObjCtrl dog) => _Dogs.Remove(dog);

    /// <summary>Hướng dạt ra khỏi các con đang ở quá gần, dài nhất là 1. Càng sát nhau đẩy càng mạnh.</summary>
    public static Vector2 GetSeparation(DogObjCtrl dog, float radius)
    {
        Vector2 own = dog.transform.position;
        Vector2 push = Vector2.zero;

        foreach (DogObjCtrl other in _Dogs)
        {
            if (other == null || other == dog) continue;

            Vector2 from = own - (Vector2)other.transform.position;
            from.x *= BODY_RATIO;

            float distance = from.magnitude;
            if (distance >= radius) continue;

            // Trùng hẳn chỗ nhau thì con vào sân trước dạt lên, con vào sau dạt xuống
            Vector2 direction = distance > 0.05f
                ? from / distance
                : new Vector2(0f, _Dogs.IndexOf(dog) < _Dogs.IndexOf(other) ? 1f : -1f);

            push += direction * (1f - distance / radius);
        }

        return Vector2.ClampMagnitude(push, 1f);
    }

    // =========================================================
    // TÌM QUANH: mỗi con một chỗ, không kéo nhau tới cùng một điểm
    // =========================================================

    private static readonly Dictionary<DogObjCtrl, Vector2> _SearchPoints = new Dictionary<DogObjCtrl, Vector2>();

    /// <summary>Bắt đầu tìm. Trả về số con đang tìm trước nó, dùng để chia hướng.</summary>
    public static int StartSearch(DogObjCtrl dog)
    {
        _SearchPoints.Remove(dog);
        return _SearchPoints.Count;
    }

    public static void SetSearchPoint(DogObjCtrl dog, Vector2 point) => _SearchPoints[dog] = point;
    public static void EndSearch(DogObjCtrl dog) => _SearchPoints.Remove(dog);

    public static bool IsSearchPointFree(DogObjCtrl dog, Vector2 point, float gap)
    {
        foreach (KeyValuePair<DogObjCtrl, Vector2> pair in _SearchPoints)
            if (pair.Key != dog && (pair.Value - point).sqrMagnitude < gap * gap) return false;

        return true;
    }

    /// <summary>Cả bầy cùng chạy tới một chỗ (nghe báo động): mỗi con nhắm lệch đi một chút để không chen nhau.</summary>
    public static Vector2 GetGatherOffset(DogObjCtrl dog, float radius)
    {
        int index = _Dogs.IndexOf(dog);
        if (index < 0 || _Dogs.Count < 2) return Vector2.zero;

        float angle = index * Mathf.PI * 2f / _Dogs.Count;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    // =========================================================
    // LƯỢT VỒ
    // =========================================================

    /// <summary>Một con vừa vồ thì chừng này giây sau con khác mới được bắt đầu. Mỗi nhiệm vụ một số (MissionSO.AttackInterval).</summary>
    public static float AttackInterval { get; set; } = 0.8f;

    private static readonly List<DogObjCtrl> _Attackers = new List<DogObjCtrl>();
    private static float _LastTurnTime = -100f;

    /// <summary>Nhiều nhất bao nhiêu con được vồ cùng lúc. 0 = không giới hạn (bản cũ).</summary>
    public static int MaxAttackers { get; set; }

    /// <summary>Có con nào ở gần đang thấy player và đang đuổi, đang vồ không.</summary>
    public static bool IsFriendHunting(DogObjCtrl dog, float range)
    {
        Vector2 position = dog.transform.position;

        foreach (DogObjCtrl other in _Dogs)
        {
            if (other == null || other == dog || !other.gameObject.activeInHierarchy) continue;
            if (!other.DogInputData.VisionDetected) continue;

            DogState state = other.DogBrain.CurrentState;
            if (state != DogState.Chase && state != DogState.Attack) continue;

            if (((Vector2)other.transform.position - position).sqrMagnitude <= range * range) return true;
        }

        return false;
    }

    public static bool CanAttack(DogObjCtrl dog)
    {
        if (MaxAttackers <= 0 || _Attackers.Contains(dog)) return true;

        for (int i = _Attackers.Count - 1; i >= 0; i--)
        {
            DogObjCtrl other = _Attackers[i];
            if (other == null || !other.gameObject.activeInHierarchy) _Attackers.RemoveAt(i);
        }

        // Đã vào tầm vồ thì ghi tên chờ lượt, kể cả khi chưa có lượt nào trống
        bool isWaiting = dog.DogInputData.VisionLevel == VisionLevel.Attack;
        if (isWaiting) _Waiting[dog] = Time.time;

        if (_Attackers.Count >= MaxAttackers || Time.time < _LastTurnTime + GetAttackInterval()) return false;

        return !isWaiting || IsMyTurn(dog);
    }

    // Mấy con cùng áp sát thì con nào lâu chưa vồ được vồ trước, không để một hai con giành hết lượt
    private static readonly Dictionary<DogObjCtrl, float> _LastAttack = new Dictionary<DogObjCtrl, float>();
    private static readonly Dictionary<DogObjCtrl, float> _Waiting = new Dictionary<DogObjCtrl, float>();
    private const float WAITING_TIME = 0.2f;

    private static bool IsMyTurn(DogObjCtrl dog)
    {
        float mine = GetLastAttack(dog);

        foreach (KeyValuePair<DogObjCtrl, float> pair in _Waiting)
        {
            if (pair.Key == null || pair.Key == dog || Time.time - pair.Value > WAITING_TIME) continue;
            if (!_Attackers.Contains(pair.Key) && GetLastAttack(pair.Key) < mine) return false;
        }

        return true;
    }

    // Player đứng sững giữa bầy chó thì mấy con vồ nối nhau luôn, đang chạy thì nghỉ đủ số trong MissionSO
    private const float STILL_INTERVAL_SHARE = 0.35f;
    private const float STILL_PLAYER_SPEED = 1f;

    public static bool IsPlayerStill => GetSmoothVelocity().sqrMagnitude < STILL_PLAYER_SPEED * STILL_PLAYER_SPEED;

    private static float GetAttackInterval() => IsPlayerStill ? AttackInterval * STILL_INTERVAL_SHARE : AttackInterval;

    private static float GetLastAttack(DogObjCtrl dog)
    {
        return _LastAttack.TryGetValue(dog, out float time) ? time : -100f;
    }

    public static void BeginAttack(DogObjCtrl dog)
    {
        if (!_Attackers.Contains(dog)) _Attackers.Add(dog);
        _LastAttack[dog] = Time.time;
        _Waiting.Remove(dog);
        _LastTurnTime = Time.time;
    }

    public static void EndAttack(DogObjCtrl dog)
    {
        if (_Attackers.Remove(dog)) _LastTurnTime = Time.time;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Dogs.Clear();
        _SearchPoints.Clear();
        _Order.Clear();
        _Sides.Clear();
        _NextRoleTime = 0f;
        _HeadingFrame = -1;
        _Velocity = Vector2.zero;
        _Chasers.Clear();
        _Attackers.Clear();
        _LastAttack.Clear();
        _Waiting.Clear();
        _LastTurnTime = -100f;
        MaxAttackers = 0;
        AttackInterval = 0.8f;
    }
}
