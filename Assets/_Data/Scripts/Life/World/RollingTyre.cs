using UnityEngine;

/// <summary>Chiếc lốp xe lăn bên cạnh Tí trong lúc đua, chạy tới đâu quay tới đó.</summary>
public class RollingTyre : MonoBehaviour
{
    private const float GAP = .95f;

    private Transform _View;
    private float _Radius;
    private float _Side = 1f;
    private float _Angle;
    private Vector2 _Last;

    public static RollingTyre Create(Sprite sprite, float height)
    {
        SpriteRenderer view = WorldProp.Upright("Lop_Xe_Lan", sprite, WorldProp.PlayerFoot + Vector2.right * GAP, height);
        RollingTyre tyre = view.transform.parent.gameObject.AddComponent<RollingTyre>();
        tyre._View = view.transform;
        tyre._Radius = height * .5f;
        tyre._Last = WorldProp.PlayerFoot;
        return tyre;
    }

    protected virtual void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;

        Vector2 player = WorldProp.PlayerFoot;
        Vector2 move = player - this._Last;
        this._Last = player;

        if (Mathf.Abs(move.x) > .004f) this._Side = Mathf.MoveTowards(this._Side, Mathf.Sign(move.x), Time.deltaTime * 9f);

        float distance = move.magnitude < 3f ? move.magnitude : 0f;
        this._Angle -= distance / this._Radius * Mathf.Rad2Deg * (this._Side >= 0f ? 1f : -1f);
        this._View.localRotation = Quaternion.Euler(0f, 0f, this._Angle);

        float hop = Mathf.Abs(Mathf.Sin(this._Angle * Mathf.Deg2Rad * .5f)) * .05f;
        this.transform.position = new Vector3(player.x + GAP * this._Side, player.y + hop - .04f, WorldProp.FOOT);
    }
}
