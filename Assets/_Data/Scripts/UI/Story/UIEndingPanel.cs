using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn kết: tranh hội làng trong sân nhà ông Bảy. Đóng lại thì chơi tự do, chó không đuổi nữa.
/// </summary>
public class UIEndingPanel : UIPanelBase
{
    [SerializeField] protected Button _ButtonContinue;
    [SerializeField] protected Button _ButtonHome;

    protected override void Start()
    {
        base.Start();

        this._ButtonContinue.onClick.AddListener(this.ClosePanel);
        this._ButtonHome.onClick.AddListener(this.GoHome);
    }

    public virtual void Show()
    {
        this.OpenPanel();
        AudioManager.Play(SoundId.JINGLE_WIN);
    }

    protected virtual void GoHome()
    {
        this.ClosePanel();
        if (GameFlowManager.Instance != null) GameFlowManager.Instance.GoHome();
    }
}
