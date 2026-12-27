using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Tấm biển báo trước "Giải lao một chút, có quảng cáo ngắn" rồi mới chiếu quảng cáo tự hiện.
/// Người chơi khỏi giật mình, và khỏi lỡ tay bấm vào quảng cáo vì đang bấm lời thoại.
/// </summary>
public class UIAdNotice : UIPanelBase
{
    [SerializeField] protected TMP_Text _Text;

    private static UIAdNotice _Instance;

    protected override void Awake()
    {
        base.Awake();
        _Instance = this;
    }

    /// <summary>Hiện biển chừng này giây rồi chạy onDone. Cảnh không có biển thì chạy luôn.</summary>
    public static void Show(float seconds, Action onDone)
    {
        if (_Instance == null || !_Instance.isActiveAndEnabled || seconds <= 0f || _Instance.IsOpen) onDone?.Invoke();
        else _Instance.StartCoroutine(_Instance.NoticeRoutine(seconds, onDone));
    }

    protected virtual IEnumerator NoticeRoutine(float seconds, Action onDone)
    {
        this._Text.text = LanguageManager.Get("ad.notice");
        this.OpenPanel();
        yield return new WaitForSecondsRealtime(seconds);

        this.ClosePanel();
        onDone?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _Instance = null;
}
