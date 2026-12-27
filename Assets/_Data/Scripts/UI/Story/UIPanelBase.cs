using UnityEngine;

/// <summary>
/// Bảng che giữa màn hình: mở thì game tạm dừng, đóng thì chạy tiếp.
/// </summary>
public abstract class UIPanelBase : StandMonoBehaviour
{
    [Header("Panel")]
    [SerializeField] protected GameObject _Panel;

    public bool IsOpen => this._Panel != null && this._Panel.activeSelf;

    protected override void Awake()
    {
        base.Awake();
        if (this._Panel != null) this._Panel.SetActive(false);
    }

    protected virtual void OnDestroy() => GamePause.Pop(this);

    protected virtual void OpenPanel()
    {
        this._Panel.SetActive(true);
        GamePause.Push(this);
        AudioManager.Play(SoundId.UI_OPEN);
    }

    protected virtual void ClosePanel()
    {
        this._Panel.SetActive(false);
        GamePause.Pop(this);
    }
}
