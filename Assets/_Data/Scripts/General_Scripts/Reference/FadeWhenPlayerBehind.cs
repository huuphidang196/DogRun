using UnityEngine;

/// <summary>
/// Vật rất lớn (tán cây đa) che mất player thì mờ bớt, để người chơi còn thấy đường chạy.
/// Vùng che là hình bầu dục tính từ chỗ đặt object này.
/// </summary>
public class FadeWhenPlayerBehind : StandMonoBehaviour
{
    [SerializeField] protected SpriteRenderer[] _Renderers = new SpriteRenderer[0];
    [Tooltip("Tâm và nửa chiều rộng, nửa chiều cao của vùng bị che")]
    [SerializeField] protected Vector2 _Center = new Vector2(0f, 8f);
    [SerializeField] protected Vector2 _Radius = new Vector2(8f, 7f);
    [Range(0f, 1f)]
    [SerializeField] protected float _Alpha = 0.45f;
    [SerializeField] protected float _FadeSpeed = 3.5f;

    private float _Current = 1f;

    protected virtual void Update()
    {
        if (PlayerCtrl.Instance == null) return;

        float goal = this.IsHiding(PlayerCtrl.Instance.transform.position) ? this._Alpha : 1f;
        if (Mathf.Approximately(this._Current, goal)) return;

        this._Current = Mathf.MoveTowards(this._Current, goal, this._FadeSpeed * Time.deltaTime);

        foreach (SpriteRenderer item in this._Renderers)
        {
            if (item == null) continue;

            Color color = item.color;
            color.a = this._Current;
            item.color = color;
        }
    }

    // Đứng trước gốc cây thì cây ở sau lưng, không che gì
    protected virtual bool IsHiding(Vector2 player)
    {
        Vector2 local = player - (Vector2)this.transform.position;
        if (local.y < 0f) return false;

        local -= this._Center;
        local.x /= Mathf.Max(0.01f, this._Radius.x);
        local.y /= Mathf.Max(0.01f, this._Radius.y);
        return local.sqrMagnitude < 1f;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = Matrix4x4.TRS(this.transform.position + (Vector3)this._Center, Quaternion.identity, new Vector3(this._Radius.x, this._Radius.y, 1f));
        Gizmos.DrawWireSphere(Vector3.zero, 1f);
    }
}
