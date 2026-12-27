using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel hướng dẫn: hình minh hoạ bên trái, chữ giải thích bên phải. Có thể gồm nhiều trang.
/// </summary>
public class UIGuidePanel : UIPanelBase
{
    [SerializeField] protected Image _ImagePicture;
    [SerializeField] protected TMP_Text _TextTitle;
    [SerializeField] protected List<TMP_Text> _TextLines = new List<TMP_Text>();
    [SerializeField] protected List<GameObject> _LineRows = new List<GameObject>();
    [SerializeField] protected Button _ButtonNext;
    [SerializeField] protected TMP_Text _TextButton;
    [SerializeField] protected TMP_Text _TextPage;

    private List<GuidePage> _Pages;
    private int _PageIndex;
    private Action _OnDone;

    protected override void Start()
    {
        base.Start();
        this._ButtonNext.onClick.AddListener(this.Next);
    }

    public virtual void Show(List<GuidePage> pages, Action onDone = null)
    {
        if (pages == null || pages.Count == 0)
        {
            onDone?.Invoke();
            return;
        }

        this._Pages = pages;
        this._PageIndex = 0;
        this._OnDone = onDone;

        this.OpenPanel();
        this.ShowPage();
    }

    protected virtual void ShowPage()
    {
        GuidePage page = this._Pages[this._PageIndex];
        bool isLast = this._PageIndex >= this._Pages.Count - 1;

        this._ImagePicture.sprite = page.Picture;
        this._TextTitle.text = LanguageManager.Get(page.TitleKey);

        for (int i = 0; i < this._TextLines.Count; i++)
        {
            bool isUsed = i < page.TextKeys.Count;

            this._LineRows[i].SetActive(isUsed);
            if (isUsed) this._TextLines[i].text = LanguageManager.Get(page.TextKeys[i]);
        }

        this._TextButton.text = LanguageManager.Get(isLast ? "guide.ok" : "guide.next");
        this._TextPage.text = this._Pages.Count > 1 ? (this._PageIndex + 1) + "/" + this._Pages.Count : "";
    }

    protected virtual void Next()
    {
        this._PageIndex++;

        if (this._PageIndex < this._Pages.Count)
        {
            this.ShowPage();
            return;
        }

        this.ClosePanel();

        Action done = this._OnDone;
        this._OnDone = null;
        done?.Invoke();
    }
}
