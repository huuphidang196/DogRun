using System.Collections;
using UnityEngine;

/// <summary>
/// Lỗ hổng hàng rào chỉ Tí chui lọt: bấm nút là chui sang bên kia, chó và ngỗng phải chạy vòng.
/// </summary>
public class FenceHole : StandMonoBehaviour
{
    private const float CRAWL_TIME = .55f;

    [SerializeField] protected Interactable _SideA;
    [SerializeField] protected Interactable _SideB;
    [Tooltip("Tâm Tí khi đứng ở mỗi bên (tính từ object này)")]
    [SerializeField] protected Vector2 _PointA;
    [SerializeField] protected Vector2 _PointB;

    private bool _IsBusy;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._SideA.Condition = this._SideB.Condition = () => !this._IsBusy;
        this._SideA.OnUsed += this.GoToB;
        this._SideB.OnUsed += this.GoToA;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._SideA.OnUsed -= this.GoToB;
        this._SideB.OnUsed -= this.GoToA;
    }

    protected virtual void GoToB() => this.StartCoroutine(this.Crawl(this._PointB));
    protected virtual void GoToA() => this.StartCoroutine(this.Crawl(this._PointA));

    protected virtual IEnumerator Crawl(Vector2 local)
    {
        this._IsBusy = true;
        PlayerBuff.Lock(CRAWL_TIME + .05f);
        AudioManager.Play(SoundId.RUSTLE);

        Rigidbody2D body = PlayerCtrl.Instance.ObjMovement.Rigidbody2D;
        Collider2D shape = PlayerCtrl.Instance.GetComponent<Collider2D>();
        Vector2 from = body.position;
        Vector2 to = (Vector2)this.transform.position + local;
        if (shape != null) shape.enabled = false;

        for (float time = 0f; time < CRAWL_TIME; time += Time.fixedDeltaTime)
        {
            body.position = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / CRAWL_TIME));
            yield return new WaitForFixedUpdate();
        }

        body.position = to;
        if (shape != null) shape.enabled = true;
        this._IsBusy = false;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere((Vector2)this.transform.position + this._PointA, .4f);
        Gizmos.DrawWireSphere((Vector2)this.transform.position + this._PointB, .4f);
    }
}
