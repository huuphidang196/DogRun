using UnityEngine;

/// <summary>
/// Con vật bỏ chạy khi Tí tới gần: gà xổng chuồng, dế. Chạy một lúc thì mệt nên đuổi mãi cũng bắt được.
/// </summary>
public class RunawayAnimal : MonoBehaviour
{
    [SerializeField] protected float _ScareDistance = 4.6f;
    [SerializeField] protected float _RunSpeed = 6.2f;
    [SerializeField] protected float _WalkSpeed = 1.2f;
    [SerializeField] protected float _RunTime = 2.6f;
    [SerializeField] protected float _RestTime = 1.5f;
    [SerializeField] protected float _RoamRadius = 9f;

    /// <summary>Chỉ hoảng khi nghe tiếng chạy, rón rén thì tới gần được (dế).</summary>
    public bool IsHearing { get; set; }

    // Dế di chuyển bằng cách nhảy
    private const float HOP_HEIGHT = .55f;
    private const float HOP_RATE = 9f;

    private PathWalker _Walker;
    private ActorView _View;
    private Vector2 _Home;
    private float _RunLeft;
    private float _RestLeft;
    private float _IdleLeft;

    public Vector2 Foot => this.transform.position;
    public bool IsTired => this._RestLeft > 0f;

    public static RunawayAnimal Create(ActorSO actor, Vector2 foot, float runSpeed, float roam, bool isHearing)
    {
        ActorView view = ActorView.Create(actor, foot, null, "Xong_" + (actor != null ? actor.Id : ""));
        RunawayAnimal animal = view.gameObject.AddComponent<RunawayAnimal>();
        animal._View = view;
        animal._Walker = view.gameObject.AddComponent<PathWalker>();
        animal._Home = foot;
        animal._RunSpeed = runSpeed;
        animal._RoamRadius = roam;
        animal._RunLeft = animal._RunTime;
        animal.IsHearing = isHearing;
        return animal;
    }

    protected virtual void Update()
    {
        if (PlayerCtrl.Instance == null || Time.deltaTime <= 0f) return;
        if (this.IsHearing) this._View.Lift = this._Walker.Velocity.sqrMagnitude > .2f ? Mathf.Abs(Mathf.Sin(Time.time * HOP_RATE)) * HOP_HEIGHT : 0f;

        Vector2 away = this.Foot - WorldProp.PlayerFoot;
        float distance = away.magnitude;
        bool isScared = distance < this._ScareDistance && (!this.IsHearing || PlayerNoise.Level >= 1f || distance < 1f);

        if (this._RestLeft > 0f)
        {
            this._RestLeft -= Time.deltaTime;
            if (this._RestLeft <= 0f) this._RunLeft = this._RunTime;
            this._Walker.MoveSpeed = this._WalkSpeed;
            if (isScared) this.RunFrom(away);
            return;
        }

        if (isScared)
        {
            this._Walker.MoveSpeed = this._RunSpeed;
            this.RunFrom(away);

            this._RunLeft -= Time.deltaTime;
            if (this._RunLeft <= 0f)
            {
                this._RestLeft = this._RestTime;
                this._Walker.Stop();
            }

            return;
        }

        this._RunLeft = Mathf.Min(this._RunTime, this._RunLeft + Time.deltaTime * .5f);
        this.Roam();
    }

    // Chạy ra xa Tí, hướng nào kẹt thì lệch dần sang hai bên
    protected virtual void RunFrom(Vector2 away)
    {
        if (!this._Walker.IsArrived && this._Walker.Velocity.sqrMagnitude > .5f && Vector2.Dot(this._Walker.Velocity, away) > 0f) return;

        Vector2 direction = away.sqrMagnitude > .01f ? away.normalized : Random.insideUnitCircle.normalized;

        for (int i = 0; i < 7; i++)
        {
            float angle = (i + 1) / 2 * 32f * (i % 2 == 0 ? 1f : -1f);
            Vector2 goal = this.Foot + (Vector2)(Quaternion.Euler(0f, 0f, angle) * direction) * 5f;

            // Chạy xa nhà quá thì vòng lại, không để lạc khắp làng
            if (Vector2.Distance(goal, this._Home) > this._RoamRadius * 1.6f) continue;
            if (!PathWalker.TryGetWalkable(goal, 1.2f, out Vector2 point)) continue;

            this._Walker.GoTo(point);
            return;
        }

        if (PathWalker.TryGetWalkable(this._Home, 2f, out Vector2 home)) this._Walker.GoTo(home);
    }

    protected virtual void Roam()
    {
        if (!this._Walker.IsArrived) return;

        this._IdleLeft -= Time.deltaTime;
        if (this._IdleLeft > 0f) return;

        this._IdleLeft = Random.Range(1.2f, 3f);
        this._Walker.MoveSpeed = this._WalkSpeed;
        if (PathWalker.TryGetWalkable(this._Home + Random.insideUnitCircle * this._RoamRadius * .5f, 1.5f, out Vector2 point)) this._Walker.GoTo(point);
    }
}
