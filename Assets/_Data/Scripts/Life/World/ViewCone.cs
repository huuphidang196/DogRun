using UnityEngine;

/// <summary>Vệt vàng hình quạt trên mặt đất cho biết người ta đang nhìn về đâu. Bị thấy thì chuyển đỏ dần.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ViewCone : MonoBehaviour
{
    private const int SEGMENTS = 18;
    private static readonly Color CALM = new Color(1f, .88f, .3f, .34f);
    private static readonly Color ALERT = new Color(1f, .32f, .2f, .5f);

    private Mesh _Mesh;
    private Color[] _Colors;

    public static ViewCone Create(Transform parent, float distance, float angle)
    {
        GameObject child = new GameObject("Vung_Nhin", typeof(MeshFilter), typeof(MeshRenderer));
        child.transform.SetParent(parent, false);

        ViewCone cone = child.AddComponent<ViewCone>();
        cone.Build(distance, angle);
        return cone;
    }

    protected virtual void Build(float distance, float angle)
    {
        Vector3[] points = new Vector3[SEGMENTS + 2];
        int[] triangles = new int[SEGMENTS * 3];
        this._Colors = new Color[points.Length];

        for (int i = 0; i <= SEGMENTS; i++)
        {
            float radians = Mathf.Lerp(-angle * .5f, angle * .5f, i / (float)SEGMENTS) * Mathf.Deg2Rad;
            points[i + 1] = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians)) * distance;
            if (i < SEGMENTS) { triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 2; triangles[i * 3 + 2] = i + 1; }
        }

        this._Mesh = new Mesh { name = "Vung_Nhin", vertices = points, triangles = triangles };
        this._Mesh.uv = new Vector2[points.Length];
        this.GetComponent<MeshFilter>().sharedMesh = this._Mesh;

        MeshRenderer renderer = this.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(LifeArt.Asset.Material);
        renderer.sortingLayerName = WorldProp.UPRIGHT_LAYER;
        renderer.sortingOrder = WorldProp.UPRIGHT_ORDER - 2;
        this.SetAlert(0f);
    }

    public virtual void SetDirection(Vector2 direction) =>
        this.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

    public virtual void SetAlert(float level)
    {
        Color color = Color.Lerp(CALM, ALERT, level);
        Color edge = color;
        edge.a *= .15f;

        for (int i = 0; i < this._Colors.Length; i++) this._Colors[i] = i == 0 ? color : edge;
        this._Mesh.colors = this._Colors;
    }

    protected virtual void OnDestroy()
    {
        if (this._Mesh != null) Destroy(this._Mesh);
        MeshRenderer renderer = this.GetComponent<MeshRenderer>();
        if (renderer != null && renderer.sharedMaterial != null) Destroy(renderer.sharedMaterial);
    }
}
