using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Khung chung của các trò chơi: bảng dặn cách chơi, điểm, kết quả ba sao và kỷ lục.
/// Lúc chơi thì làng đứng yên nên mọi chuyển động ở đây tính theo thời gian thật.
/// </summary>
public abstract class UIMiniGame : UIPanelBase
{
    [Header("Trò chơi")]
    [SerializeField] protected string _Id;
    [SerializeField] protected RectTransform _Stage;
    [SerializeField] protected TMP_Text _TextScore;
    [SerializeField] protected TMP_Text _TextInfo;
    [SerializeField] protected Button _ButtonClose;

    [Header("Cách chơi")]
    [SerializeField] protected GameObject _Intro;
    [SerializeField] protected Button _ButtonStart;

    [Header("Kết quả")]
    [SerializeField] protected GameObject _Result;
    [SerializeField] protected List<Image> _Stars = new List<Image>();
    [SerializeField] protected Sprite _StarOn;
    [SerializeField] protected Sprite _StarOff;
    [SerializeField] protected TMP_Text _TextResult;
    [SerializeField] protected TMP_Text _TextMoney;
    [SerializeField] protected Button _ButtonAgain;
    [SerializeField] protected Button _ButtonExit;

    [Tooltip("Điểm để được một, hai, ba sao")]
    [SerializeField] protected Vector3Int _StarScores = new Vector3Int(1, 2, 3);

    private Action<int> _OnEnd;
    private int _BestStars;

    public string Id => this._Id;
    public bool IsPlaying { get; private set; }
    public int Score { get; private set; }

    protected static float DeltaTime => Mathf.Min(Time.unscaledDeltaTime, .05f);

    protected override void Start()
    {
        base.Start();
        this._ButtonStart.onClick.AddListener(this.Begin);
        this._ButtonAgain.onClick.AddListener(this.Begin);
        this._ButtonExit.onClick.AddListener(this.Close);
        this._ButtonClose.onClick.AddListener(this.Close);
    }

    public virtual void Open(Action<int> onEnd)
    {
        if (this.IsOpen) return;

        this._OnEnd = onEnd;
        this._BestStars = 0;
        this.IsPlaying = false;
        this._Intro.SetActive(true);
        this._Result.SetActive(false);

        this.OpenPanel();
        this.SetScore(0);
        this.PrepareStage();
        AudioManager.HoldMusic(SoundId.MUSIC_GAME, .6f);
    }

    protected virtual void Begin()
    {
        this.StopAllCoroutines();
        this._Intro.SetActive(false);
        this._Result.SetActive(false);
        this.SetScore(0);
        this.IsPlaying = true;
        this.StartRound();
    }

    protected virtual void Close()
    {
        if (!this.IsOpen) return;

        this.StopAllCoroutines();
        this.IsPlaying = false;
        AudioManager.ReleaseMusic();
        this.ClosePanel();

        Action<int> end = this._OnEnd;
        this._OnEnd = null;
        end?.Invoke(this._BestStars);
    }

    protected virtual void Update()
    {
        if (this.IsOpen && this.IsPlaying) this.TickRound(DeltaTime);
    }

    protected virtual void SetScore(int score)
    {
        this.Score = score;
        if (this._TextScore != null) this._TextScore.text = score.ToString();
    }

    protected virtual int GetStars(int score) =>
        score >= this._StarScores.z ? 3 : score >= this._StarScores.y ? 2 : score >= this._StarScores.x ? 1 : 0;

    protected virtual void EndRound()
    {
        if (!this.IsPlaying) return;

        this.IsPlaying = false;
        this.StartCoroutine(this.ResultRoutine());
    }

    protected virtual IEnumerator ResultRoutine()
    {
        yield return new WaitForSecondsRealtime(.8f);

        int stars = this.GetStars(this.Score);
        int record = Life.GetCount(Life.Data.Records, this._Id);
        int money = MiniGameHub.Instance.Reward(this._Id, this.Score, stars);
        this._BestStars = Mathf.Max(this._BestStars, stars);

        this._TextResult.text = string.Format(LanguageManager.Get("game.result"), this.Score, Mathf.Max(record, this.Score));
        this._TextMoney.text = "+" + money;
        foreach (Image star in this._Stars) star.sprite = this._StarOff;
        this._Result.SetActive(true);
        AudioManager.Play(stars > 0 ? SoundId.JINGLE_WIN : SoundId.JINGLE_LOSE);

        for (int i = 0; i < stars && i < this._Stars.Count; i++)
        {
            yield return new WaitForSecondsRealtime(.28f);
            this._Stars[i].sprite = this._StarOn;
            AudioManager.Play(SoundId.STAR);
        }
    }

    /// <summary>Bày sẵn sân chơi phía sau bảng dặn cách chơi.</summary>
    protected virtual void PrepareStage() { }
    protected abstract void StartRound();
    protected abstract void TickRound(float deltaTime);

    // =========================================================
    // ĐỒ NGHỀ
    // =========================================================

    protected Image AddImage(string name, Sprite sprite, Vector2 position, float width, Transform parent = null)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(Image)) { layer = 5 };
        RectTransform rect = (RectTransform)child.transform;
        rect.SetParent(parent != null ? parent : this._Stage, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = sprite != null ? new Vector2(width, width * sprite.rect.height / sprite.rect.width) : Vector2.one * width;

        Image image = child.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    protected static void Punch(Transform target, float amount, float progress) =>
        target.localScale = Vector3.one * (1f + amount * Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI));
}
