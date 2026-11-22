
using UnityEngine;

public class InputManagerInstance : Singleton<InputManagerInstance>
{
    [Header("Patrol Area")]
    [SerializeField] private PolygonCollider2D m_PatrolArea;

    public PolygonCollider2D PatrolArea => this.m_PatrolArea;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadPatrolArea();
    }

    private void LoadPatrolArea()
    {
        if (this.m_PatrolArea != null) return;

        Transform patrolArea = transform.Find("Patrol_Area");

        if (patrolArea == null)
        {
            Debug.LogError("Cannot find Patrol_Area!", this);
            return;
        }

        this.m_PatrolArea =
            patrolArea.GetComponent<PolygonCollider2D>();

        if (this.m_PatrolArea == null)
        {
            Debug.LogError(
                "Patrol_Area does not have PolygonCollider2D!",
                this
            );
        }
    }

    public virtual bool CheckInsidePatrolArea(Vector2 position)
    {
        if (this.m_PatrolArea == null) return false;

        return this.m_PatrolArea.OverlapPoint(position);
    }

    public virtual bool TryGetRandomPointInPatrolArea(
        out Vector2 position,
        int maxAttempts = 30)
    {
        position = Vector2.zero;

        if (this.m_PatrolArea == null) return false;

        Bounds bounds = this.m_PatrolArea.bounds;

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(bounds.min.x, bounds.max.x),
                Random.Range(bounds.min.y, bounds.max.y)
            );

            if (!this.CheckInsidePatrolArea(candidate))
                continue;

            position = candidate;
            return true;
        }

        return false;
    }
}
