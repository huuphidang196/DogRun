using UnityEngine;

/// <summary>
/// Người hoặc con vật đi theo Tí: bé Na tới trường, con nghé về chuồng, chó đi cùng.
/// Tí đi nhanh quá thì đứng lại chờ, có con dữ ở gần thì sợ không dám đi.
/// </summary>
public class FollowerNpc : MonoBehaviour
{
    [SerializeField] protected float _KeepDistance = 1.7f;
    [SerializeField] protected float _LoseDistance = 8f;

    private PathWalker _Walker;
    private ActorView _View;

    public float MoveSpeed { get; set; } = 3.6f;
    public float KeepDistance { get => this._KeepDistance; set => this._KeepDistance = value; }
    /// <summary>Không bao giờ lạc, tụt lại xa quá thì chạy nhanh hơn (chó đi cùng).</summary>
    public bool IsLoyal { get; set; }
    public bool IsScared { get; private set; }
    public bool IsLost { get; private set; }
    public ActorView View => this._View;
    public PathWalker Walker => this._Walker;
    public Vector2 Foot => this.transform.position;

    public static FollowerNpc Create(ActorSO actor, Vector2 foot, float speed, string name = null)
    {
        ActorView view = ActorView.Create(actor, foot, null, name);
        FollowerNpc npc = view.gameObject.AddComponent<FollowerNpc>();
        npc._View = view;
        npc._Walker = view.gameObject.AddComponent<PathWalker>();
        npc.MoveSpeed = speed;
        return npc;
    }

    protected virtual void Update()
    {
        if (PlayerCtrl.Instance == null || Time.deltaTime <= 0f) return;

        Vector2 player = WorldProp.PlayerFoot;
        float distance = Vector2.Distance(this.Foot, player);

        this.IsScared = !this.IsLoyal && Chaser.IsAnyHunting(this.Foot, 5.5f);
        this.IsLost = !this.IsLoyal && distance > this._LoseDistance;

        if (this.IsScared || this.IsLost || distance < this._KeepDistance)
        {
            this._Walker.Stop();
            return;
        }

        float speed = this.MoveSpeed;
        if (this.IsLoyal) speed = distance > 5f ? this.MoveSpeed * 1.35f : Mathf.Lerp(2.2f, this.MoveSpeed, (distance - this._KeepDistance) / 2.5f);

        this._Walker.MoveSpeed = speed;
        this._Walker.GoTo(player);
    }
}
