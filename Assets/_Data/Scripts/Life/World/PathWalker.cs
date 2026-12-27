using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

/// <summary>
/// Đi tới một điểm trong làng theo lưới đường đi của A*, vòng qua nhà cửa, cây cối.
/// Dùng cho người dẫn đường, con vật rượt đuổi, bạn chạy đua. Không có va chạm vật lý nên không húc vào Tí.
/// </summary>
public class PathWalker : MonoBehaviour
{
    [Tooltip("Tới gần điểm rẽ chừng này thì nhắm điểm kế tiếp")]
    [SerializeField] protected float _TurnDistance = .45f;
    [Tooltip("Đích đang di chuyển thì bao lâu tính đường lại một lần")]
    [SerializeField] protected float _RepathTime = .4f;

    private readonly List<Vector3> _Path = new List<Vector3>();
    private int _Index;
    private float _RepathTimer;
    private bool _IsPending;
    private Vector2 _Goal;
    private Vector2 _PathGoal;
    private bool _HasGoal;
    private int _Ticket;

    public float MoveSpeed { get; set; } = 3f;
    public Vector2 Position => this.transform.position;
    public Vector2 Goal => this._Goal;
    public Vector2 Velocity { get; private set; }

    /// <summary>Đã tới đích (hoặc chưa được giao đích nào).</summary>
    public bool IsArrived => !this._HasGoal;

    public virtual void GoTo(Vector2 goal)
    {
        bool isNew = !this._HasGoal || (goal - this._PathGoal).sqrMagnitude > .6f;

        this._Goal = goal;
        this._HasGoal = true;

        if (isNew && this._RepathTimer <= 0f) this.RequestPath();
    }

    public virtual void Stop()
    {
        this._HasGoal = false;
        this._Path.Clear();
        this._Ticket++;
        this._IsPending = false;
        this.Velocity = Vector2.zero;
    }

    public virtual void Teleport(Vector2 position)
    {
        this.Stop();
        this.transform.position = new Vector3(position.x, position.y, this.transform.position.z);
    }

    protected virtual void RequestPath()
    {
        if (this._IsPending || AstarPath.active == null) return;

        this._RepathTimer = this._RepathTime;
        this._IsPending = true;
        this._PathGoal = this._Goal;

        int ticket = ++this._Ticket;
        ABPath path = ABPath.Construct(this.transform.position, this._Goal, result => this.HandlePath(result, ticket));
        AstarPath.StartPath(path);
    }

    protected virtual void HandlePath(Path path, int ticket)
    {
        // Đã giao đích khác hoặc đã bị xoá trong lúc chờ tính
        if (this == null || ticket != this._Ticket) return;

        this._IsPending = false;
        if (path.error || path.vectorPath == null || path.vectorPath.Count == 0) return;

        this._Path.Clear();
        this._Path.AddRange(path.vectorPath);
        this._Index = this._Path.Count > 1 ? 1 : 0;
    }

    protected virtual void Update()
    {
        this.Velocity = Vector2.zero;
        if (this._RepathTimer > 0f) this._RepathTimer -= Time.deltaTime;
        if (!this._HasGoal || Time.deltaTime <= 0f) return;

        if (this._RepathTimer <= 0f && (this._Goal - this._PathGoal).sqrMagnitude > .3f) this.RequestPath();
        if (this._Path.Count == 0)
        {
            if (!this._IsPending && this._RepathTimer <= 0f) this.RequestPath();
            return;
        }

        Vector2 position = this.transform.position;
        float left = this.MoveSpeed * Time.deltaTime;

        while (left > 0f && this._Index < this._Path.Count)
        {
            Vector2 corner = this._Path[this._Index];
            Vector2 toCorner = corner - position;
            float distance = toCorner.magnitude;
            bool isLast = this._Index == this._Path.Count - 1;

            if (distance <= (isLast ? .05f : this._TurnDistance))
            {
                this._Index++;
                continue;
            }

            float step = Mathf.Min(left, distance);
            position += toCorner / distance * step;
            left -= step;
        }

        this.Velocity = (position - (Vector2)this.transform.position) / Time.deltaTime;
        this.transform.position = new Vector3(position.x, position.y, this.transform.position.z);

        if (this._Index >= this._Path.Count && (this._Goal - this._PathGoal).sqrMagnitude <= .3f)
        {
            this._HasGoal = false;
            this._Path.Clear();
        }
    }

    protected virtual void OnDisable() => this.Stop();

    /// <summary>Chỗ đi được gần một điểm nhất. Trả về false nếu quanh đó không có chỗ nào.</summary>
    public static bool TryGetWalkable(Vector2 near, float maxDistance, out Vector2 point)
    {
        point = near;
        if (AstarPath.active == null) return false;

        NNInfo info = AstarPath.active.GetNearest(near, NNConstraint.Default);
        if (info.node == null || !info.node.Walkable) return false;

        point = (Vector3)info.position;
        return (point - near).sqrMagnitude <= maxDistance * maxDistance;
    }
}
