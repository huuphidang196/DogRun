using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Đang mở cửa hàng hoặc Cài đặt thì ẩn thanh trên, các nút và joystick cho gọn màn hình; đóng lại thì hiện ra.
/// </summary>
public class UIHudVisibility : StandMonoBehaviour
{
    [SerializeField] protected List<GameObject> _Panels = new List<GameObject>();
    [SerializeField] protected List<CanvasGroup> _Groups = new List<CanvasGroup>();
    [SerializeField] protected float _FadeSpeed = 8f;

    private float _Alpha = 1f;

    protected virtual void Update()
    {
        bool isHidden = this.IsAnyPanelOpen();
        float goal = isHidden ? 0f : 1f;

        if (Mathf.Approximately(this._Alpha, goal)) return;

        // Theo thời gian thật vì mở Cài đặt thì game đang tạm dừng
        this._Alpha = Mathf.MoveTowards(this._Alpha, goal, this._FadeSpeed * Time.unscaledDeltaTime);

        foreach (CanvasGroup group in this._Groups)
        {
            if (group == null) continue;

            group.alpha = this._Alpha;
            group.blocksRaycasts = !isHidden;
        }
    }

    protected virtual bool IsAnyPanelOpen()
    {
        foreach (GameObject panel in this._Panels)
        {
            if (panel != null && panel.activeInHierarchy) return true;
        }

        return false;
    }
}
