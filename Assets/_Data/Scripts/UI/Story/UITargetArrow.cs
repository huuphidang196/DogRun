using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mũi tên ở mép màn hình chỉ về phía mục tiêu khi mục tiêu còn nằm ngoài khung hình.
/// </summary>
public class UITargetArrow : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Arrow;
    [Tooltip("Phần xoay theo hướng, hình món đồ ở giữa thì đứng yên")]
    [SerializeField] protected RectTransform _Pointer;
    [SerializeField] protected Image _Icon;
    [SerializeField] protected CanvasGroup _Group;
    [Tooltip("Cách mép trái phải, trên, dưới màn hình")]
    [SerializeField] protected float _MarginSide = 120f;
    [SerializeField] protected float _MarginTop = 250f;
    [SerializeField] protected float _MarginBottom = 130f;

    [Tooltip("Không đè lên các phần này: thẻ chỉ dẫn, dòng nhắc, nút ném, joystick")]
    [SerializeField] protected List<RectTransform> _Avoids = new List<RectTransform>();
    [SerializeField] protected float _AvoidGap = 72f;

    private RectTransform _Area;

    protected override void Awake()
    {
        base.Awake();
        this._Area = this._Arrow.parent as RectTransform;
        this._Group.alpha = 0f;
    }

    protected virtual void LateUpdate()
    {
        bool isShow = this.TryGetDirection(out Vector2 position, out float angle);

        this._Group.alpha = Mathf.MoveTowards(this._Group.alpha, isShow ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        if (!isShow) return;

        float pulse = 1f + .06f * Mathf.Sin(Time.unscaledTime * 6f);
        this._Arrow.anchoredPosition = position;
        this._Arrow.localScale = Vector3.one * pulse;
        this._Pointer.localRotation = Quaternion.Euler(0f, 0f, angle);

        Sprite icon = Objective.Current.GetObjectiveIcon();
        if (this._Icon.sprite != icon) this._Icon.sprite = icon;
        this._Icon.enabled = icon != null;
    }

    protected virtual bool TryGetDirection(out Vector2 position, out float angle)
    {
        position = Vector2.zero;
        angle = 0f;

        Camera view = Camera.main;
        if (view == null || Objective.Current == null) return false;
        if (!Objective.Current.TryGetTarget(out Vector2 target)) return false;

        Vector3 point = view.WorldToViewportPoint(target);

        // Mục tiêu đã nằm trong khung hình: dấu trên mặt đất lo phần còn lại
        if (point.x > .06f && point.x < .94f && point.y > .1f && point.y < .84f) return false;

        Rect rect = this._Area.rect;
        Vector2 goal = new Vector2((point.x - .5f) * rect.width, (point.y - .5f) * rect.height);
        Vector2 center = new Vector2(0f, (this._MarginBottom - this._MarginTop) * .5f);
        Vector2 direction = goal - center;
        if (direction.sqrMagnitude < 1f) return false;

        // Kéo điểm về sát mép theo đúng hướng
        float halfWidth = rect.width * .5f - this._MarginSide;
        float halfHeight = rect.height * .5f - (this._MarginTop + this._MarginBottom) * .5f;
        float scale = Mathf.Min(
            halfWidth / Mathf.Max(.01f, Mathf.Abs(direction.x)),
            halfHeight / Mathf.Max(.01f, Mathf.Abs(direction.y))
        );

        position = this.AvoidOthers(center + direction * Mathf.Min(1f, scale));
        angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return true;
    }

    private static readonly Vector3[] _Corners = new Vector3[4];

    // Trúng phần nào thì trượt theo chiều dọc về phía giữa màn hình cho tới khi hết đè
    protected virtual Vector2 AvoidOthers(Vector2 position)
    {
        foreach (RectTransform other in this._Avoids)
        {
            if (other == null || !other.gameObject.activeInHierarchy) continue;
            if (other.TryGetComponent(out CanvasGroup group) && group.alpha < .05f) continue;

            other.GetWorldCorners(_Corners);
            Vector2 min = this._Area.InverseTransformPoint(_Corners[0]);
            Vector2 max = this._Area.InverseTransformPoint(_Corners[2]);

            if (position.x < min.x - this._AvoidGap || position.x > max.x + this._AvoidGap) continue;
            if (position.y < min.y - this._AvoidGap || position.y > max.y + this._AvoidGap) continue;

            position.y = (min.y + max.y) * .5f > 0f ? min.y - this._AvoidGap : max.y + this._AvoidGap;
        }

        return position;
    }
}
