using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Thứ ném dép trúng được mà không phải chó: quả cầu trên mái, chim sẻ, gà chọi, trâu.
/// Khi có món nào ở trong tầm thì dép tự nhắm vào món gần nhất, giống như nhắm chó.
/// </summary>
public class ThrowTarget : MonoBehaviour
{
    public static readonly List<ThrowTarget> All = new List<ThrowTarget>();

    [Tooltip("Dép tới gần điểm này chừng ấy thì tính là trúng")]
    [SerializeField] protected float _HitRadius = .8f;
    [SerializeField] protected Vector2 _Offset;
    [Tooltip("Nằm trên cao (mái nhà, cành cây): dép bay qua đầu tường, không bị nhà cửa chặn")]
    [SerializeField] protected bool _IsHigh;
    [Tooltip("Tí phải đứng gần chừng này thì dép mới nhắm vào")]
    [SerializeField] protected float _AimDistance = 11f;

    public bool IsHigh => this._IsHigh;
    public float HitRadius => this._HitRadius;
    public Vector2 Point => (Vector2)this.transform.position + this._Offset;
    public Func<bool> Condition { get; set; }

    /// <summary>Bị ném trúng: hướng dép bay tới.</summary>
    public event Action<Vector2> OnHit;

    public virtual void SetUp(float hitRadius, Vector2 offset, bool isHigh, float aimDistance)
    {
        this._HitRadius = hitRadius;
        this._Offset = offset;
        this._IsHigh = isHigh;
        this._AimDistance = aimDistance;
    }

    protected virtual void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    protected virtual void OnDisable() => All.Remove(this);

    public virtual void Hit(Vector2 direction) => this.OnHit?.Invoke(direction);

    public static ThrowTarget FindNearest(Vector2 position, float maxDistance)
    {
        ThrowTarget best = null;
        float bestDistance = maxDistance;

        foreach (ThrowTarget target in All)
        {
            if (target == null || target.Condition != null && !target.Condition()) continue;

            float distance = Vector2.Distance(position, target.Point);
            if (distance > target._AimDistance || distance >= bestDistance || !IsOnScreen(target.Point)) continue;

            bestDistance = distance;
            best = target;
        }

        return best;
    }

    // Dép bay khỏi màn hình là biến mất, nên không nhắm vào thứ người chơi chưa nhìn thấy
    private static bool IsOnScreen(Vector2 point)
    {
        Camera view = Camera.main;
        if (view == null) return true;

        Vector3 place = view.WorldToViewportPoint(point);
        return place.x > .01f && place.x < .99f && place.y > .01f && place.y < .99f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => All.Clear();
}
