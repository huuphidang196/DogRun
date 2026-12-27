using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bảng tin: ba tờ giấy, mỗi tờ một việc. Chạm vào tờ nào là nhận việc đó.</summary>
public class UIBoardPanel : UIPanelBase
{
    [System.Serializable]
    public class Card
    {
        public GameObject Root;
        public Button Button;
        public Image Icon;
        public TMP_Text Title;
        public TMP_Text Note;
        public TMP_Text Giver;
        public TMP_Text Money;
        public List<Image> Stars = new List<Image>();
    }

    [SerializeField] protected List<Card> _Cards = new List<Card>();
    [SerializeField] protected Sprite _StarOn;
    [SerializeField] protected Sprite _StarOff;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected Button _ButtonRefresh;
    [SerializeField] protected TMP_Text _TextCount;

    protected override void Start()
    {
        base.Start();
        this._ButtonClose.onClick.AddListener(this.Close);
        this._ButtonRefresh.onClick.AddListener(this.ClickRefresh);

        for (int i = 0; i < this._Cards.Count; i++)
        {
            int index = i;
            this._Cards[i].Button.onClick.AddListener(() => this.Accept(index));
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        JobBoard.OnChanged += this.Refresh;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        JobBoard.OnChanged -= this.Refresh;
    }

    public virtual void Show()
    {
        if (this.IsOpen) return;
        this.OpenPanel();
        this.Refresh();
    }

    protected virtual void Close()
    {
        if (this.IsOpen) this.ClosePanel();
    }

    protected virtual void Refresh()
    {
        if (!this.IsOpen) return;
        List<QuestSO> jobs = JobBoard.Instance.Jobs;

        for (int i = 0; i < this._Cards.Count; i++)
        {
            Card card = this._Cards[i];
            bool isShow = i < jobs.Count;
            card.Root.SetActive(isShow);
            if (!isShow) continue;

            QuestSO quest = jobs[i];
            QuestRecord record = Life.GetQuest(quest.Id);

            card.Icon.sprite = quest.Icon;
            card.Icon.enabled = quest.Icon != null;
            card.Title.text = LanguageManager.Get(quest.TitleKey);
            card.Note.text = LanguageManager.Get(quest.NoteKey);
            card.Giver.text = LanguageManager.Get(quest.GiverKey);
            card.Money.text = UITextMoney.Format(quest.RewardMoney);
            for (int k = 0; k < card.Stars.Count; k++) card.Stars[k].sprite = record != null && k < record.Stars ? this._StarOn : this._StarOff;
        }

        this._ButtonRefresh.gameObject.SetActive(AdsManager.CanShowRewarded(AdPlace.NewJobs));
        this._TextCount.text = string.Format(LanguageManager.Get("board.count"), Life.Data.JobCount);
    }

    protected virtual void Accept(int index)
    {
        if (!this.IsOpen || index >= JobBoard.Instance.Jobs.Count) return;

        QuestSO quest = JobBoard.Instance.Jobs[index];
        this.Close();
        if (JobBoard.Instance.Accept(quest)) UIToast.Show(LanguageManager.Get(quest.TitleKey));
    }

    protected virtual void ClickRefresh()
    {
        AdsManager.ShowRewarded(AdPlace.NewJobs, () => JobBoard.Instance.Refresh());
    }
}
