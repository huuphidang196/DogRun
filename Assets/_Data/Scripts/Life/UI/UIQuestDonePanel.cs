using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng xong việc: ba sao hiện lần lượt, tiền thưởng, kỷ niệm mới, nút xem quảng cáo để nhân đôi tiền.
/// </summary>
public class UIQuestDonePanel : UIPanelBase
{
    [SerializeField] protected TMP_Text _TextTitle;
    [SerializeField] protected Image _ImageIcon;
    [SerializeField] protected List<Image> _Stars = new List<Image>();
    [SerializeField] protected Sprite _StarOn;
    [SerializeField] protected Sprite _StarOff;
    [SerializeField] protected List<TMP_Text> _StarTexts = new List<TMP_Text>();
    [SerializeField] protected TMP_Text _TextMoney;
    [SerializeField] protected TMP_Text _TextExtra;
    [SerializeField] protected GameObject _MemoryRow;
    [SerializeField] protected Image _ImageMemory;
    [SerializeField] protected TMP_Text _TextMemory;
    [SerializeField] protected Button _ButtonContinue;
    [SerializeField] protected Button _ButtonDouble;
    [Tooltip("Chỉ hiện ngay sau một quảng cáo tự hiện: mời mua Tắt quảng cáo")]
    [SerializeField] protected Button _ButtonNoAds;
    [SerializeField] protected TMP_Text _TextNoAds;

    private Action _OnDone;
    private int _Money;

    protected override void Start()
    {
        base.Start();
        this._ButtonContinue.onClick.AddListener(this.Close);
        this._ButtonDouble.onClick.AddListener(this.ClickDouble);
        this._ButtonNoAds.onClick.AddListener(() => IapManager.Buy(AdsManager.NoAdsItem));
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ShopService.OnBought += this.HandleBought;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ShopService.OnBought -= this.HandleBought;
    }

    protected virtual void HandleBought(ShopItemSO item)
    {
        if (!this.IsOpen || !AdsManager.IsNoAds || !this._ButtonNoAds.gameObject.activeSelf) return;

        this._ButtonNoAds.gameObject.SetActive(false);
        AudioManager.Play(SoundId.JINGLE_MEMORY);
        UIToast.Show(string.Format(LanguageManager.Get("shop.got"), LanguageManager.Get(item.TitleKey)));
    }

    public virtual void Show(QuestSO quest, int stars, int money, bool isFirst, Action onDone)
    {
        // Quảng cáo xen kẽ (hiếm) nằm trước bảng này, xem xong hay không có thì bảng mới mở.
        // Truyện của bố, chuyện của mấy con chó, việc có tranh kết (đêm giao thừa) thì để trọn cảm xúc; vừa làm hỏng việc thì đang bực, cũng không chen vào
        bool isStory = quest.Group == QuestGroup.Chapter || quest.Group == QuestGroup.Dog || quest.Picture != null;
        AdsManager.ShowInterstitial(() => this.Open(quest, stars, money, isFirst, onDone), !isStory && stars >= 2);
    }

    protected virtual void Open(QuestSO quest, int stars, int money, bool isFirst, Action onDone)
    {
        this._OnDone = onDone;
        this._Money = money;

        this._TextTitle.text = LanguageManager.Get(quest.TitleKey);
        this._ImageIcon.sprite = quest.Icon;
        this._ImageIcon.enabled = quest.Icon != null;
        this._TextMoney.text = "+" + UITextMoney.Format(money);

        List<string> extra = new List<string>();
        if (quest.RewardSlipper > 0) extra.Add(Extra(quest.RewardSlipper, "bag.Slipper"));
        if (quest.RewardBanana > 0) extra.Add(Extra(quest.RewardBanana, "bag.Banana"));
        if (quest.RewardBait > 0) extra.Add(Extra(quest.RewardBait, "bag.SuperFishingBait"));
        this._TextExtra.text = string.Join("   ", extra);

        MemorySO memory = isFirst ? MemoryBook.Find(quest.MemoryId) : null;
        this._MemoryRow.SetActive(memory != null);
        if (memory != null)
        {
            this._ImageMemory.sprite = memory.Icon;
            this._TextMemory.text = LanguageManager.Get(memory.TitleKey);
        }

        this._ButtonDouble.gameObject.SetActive(money > 0 && AdsManager.CanShowRewarded(AdPlace.DoubleReward));

        ShopItemSO noAds = AdsManager.NoAdsItem;
        bool isOffer = AdsManager.TakeNoAdsOffer() && noAds != null;
        this._ButtonNoAds.gameObject.SetActive(isOffer);
        if (isOffer) this._TextNoAds.text = string.Format(LanguageManager.Get("ad.off"), IapManager.GetPrice(noAds));

        this.OpenPanel();
        AudioManager.Play(SoundId.JINGLE_WIN);
        this.StartCoroutine(this.StarRoutine(stars));
    }

    protected virtual IEnumerator StarRoutine(int stars)
    {
        for (int i = 0; i < this._Stars.Count; i++)
        {
            this._Stars[i].sprite = this._StarOff;
            this._Stars[i].transform.localScale = Vector3.one;
            if (i < this._StarTexts.Count) this._StarTexts[i].alpha = i < stars ? 1f : .45f;
        }

        yield return new WaitForSecondsRealtime(.35f);

        for (int i = 0; i < Mathf.Min(stars, this._Stars.Count); i++)
        {
            this._Stars[i].sprite = this._StarOn;
            AudioManager.Play(SoundId.STAR);

            for (float time = 0f; time < .24f; time += Time.unscaledDeltaTime)
            {
                this._Stars[i].transform.localScale = Vector3.one * (1f + .45f * Mathf.Sin(time / .24f * Mathf.PI));
                yield return null;
            }

            this._Stars[i].transform.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(.12f);
        }
    }

    protected virtual void ClickDouble()
    {
        this._ButtonDouble.gameObject.SetActive(false);
        AdsManager.ShowRewarded(AdPlace.DoubleReward, () =>
        {
            PlayerCtrl.Instance.PlayerWallet.AddMoney(this._Money);
            this._TextMoney.text = "+" + UITextMoney.Format(this._Money * 2);
            AudioManager.Play(SoundId.COIN);
        });
    }

    protected virtual void Close()
    {
        if (!this.IsOpen) return;

        this.StopAllCoroutines();
        this.ClosePanel();

        Action done = this._OnDone;
        this._OnDone = null;
        done?.Invoke();
    }

    private static string Extra(int amount, string nameKey) =>
        string.Format(LanguageManager.Get("done.extra"), amount, LanguageManager.Get(nameKey));
}
