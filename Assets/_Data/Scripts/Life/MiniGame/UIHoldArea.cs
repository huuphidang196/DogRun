using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Vùng giữ tay trên màn hình: IsHeld đúng khi đang có ngón tay đè lên.</summary>
public class UIHoldArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private int _Count;

    public bool IsHeld => this._Count > 0;

    public void OnPointerDown(PointerEventData data) => this._Count++;
    public void OnPointerUp(PointerEventData data) => this._Count = Mathf.Max(0, this._Count - 1);

    private void OnDisable() => this._Count = 0;
}
