using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ô ăn quan với ông Năm hoặc bé Na. Chạm một ô bên mình rồi chọn hướng rải. Luật nằm ở MandarinBoard.
/// </summary>
public class UIMandarinGame : UIMiniGame
{
    [Header("Ô ăn quan")]
    [Tooltip("Tâm mười hai ô trên bàn, theo thứ tự trong MandarinBoard")]
    [SerializeField] protected List<Vector2> _PitPoints = new List<Vector2>();
    [SerializeField] protected List<Button> _PitButtons = new List<Button>();
    [SerializeField] protected List<Sprite> _StoneSprites = new List<Sprite>();
    [SerializeField] protected Sprite _QuanSprite;
    [SerializeField] protected TMP_FontAsset _Font;
    [SerializeField] protected Button _ArrowLeft;
    [SerializeField] protected Button _ArrowRight;
    [SerializeField] protected Image _Select;
    [SerializeField] protected TMP_Text _TextRival;
    [SerializeField] protected float _DropTime = .17f;
    [Tooltip("Số càng lớn máy càng hay đi nhầm")]
    [SerializeField] protected float _RivalNoise = 5f;

    private readonly MandarinBoard _Board = new MandarinBoard();
    private readonly MandarinBoard _View = new MandarinBoard();
    private readonly List<RectTransform> _PitRoots = new List<RectTransform>();
    private readonly List<TMP_Text> _PitTexts = new List<TMP_Text>();
    private System.Random _Random = new System.Random();
    private int _Pit = -1;
    private bool _IsMyTurn;

    protected override void Start()
    {
        base.Start();
        this._ArrowLeft.onClick.AddListener(() => this.Choose(-1));
        this._ArrowRight.onClick.AddListener(() => this.Choose(1));

        for (int i = 0; i < this._PitButtons.Count; i++)
        {
            int pit = i + 1;
            this._PitButtons[i].onClick.AddListener(() => this.SelectPit(pit));
        }
    }

    protected override void PrepareStage()
    {
        this.CreatePits();
        this._Board.Reset();
        this._View.CopyFrom(this._Board);
        this.SelectPit(-1);
        this.DrawAll();
        this.ShowScores();
        this._TextInfo.text = "";
    }

    protected override void StartRound()
    {
        this._Random = new System.Random(System.Environment.TickCount);
        this.PrepareStage();
        this.StartTurn(true);
    }

    protected override void TickRound(float deltaTime)
    {
        if (this._Pit < 0) return;
        float wave = 1f + .06f * Mathf.Sin(Time.unscaledTime * 6f);
        this._ArrowLeft.transform.localScale = this._ArrowRight.transform.localScale = Vector3.one * wave;
    }

    protected virtual void CreatePits()
    {
        if (this._PitRoots.Count > 0) return;

        for (int i = 0; i < MandarinBoard.PITS; i++)
        {
            RectTransform root = new GameObject("O_" + i, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            root.SetParent(this._Stage, false);
            root.anchoredPosition = this._PitPoints[i];
            this._PitRoots.Add(root);

            GameObject label = new GameObject("So_" + i, typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = 5 };
            label.transform.SetParent(this._Stage, false);
            TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
            text.font = this._Font;
            text.fontSize = 30f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(70f, 40f);
            text.rectTransform.anchoredPosition = this._PitPoints[i] + new Vector2(MandarinBoard.IsQuanPit(i) ? 0f : 48f, MandarinBoard.IsQuanPit(i) ? -128f : i < 6 ? -52f : 52f);
            this._PitTexts.Add(text);
        }

        // Nút và mũi tên phải nằm trên sỏi
        foreach (Button button in this._PitButtons) button.transform.SetAsLastSibling();
        this._Select.transform.SetAsLastSibling();
        this._ArrowLeft.transform.SetAsLastSibling();
        this._ArrowRight.transform.SetAsLastSibling();
    }

    // =========================================================
    // LƯỢT ĐI
    // =========================================================

    protected virtual void StartTurn(bool isMine)
    {
        if (this._Board.IsOver)
        {
            this.StartCoroutine(this.FinishRoutine());
            return;
        }

        int side = isMine ? 0 : 1;
        if (this._Board.IsSideEmpty(side))
        {
            this._Board.Refill(side);
            this._View.CopyFrom(this._Board);
            this.DrawAll();
            this.ShowScores();
        }

        this._IsMyTurn = isMine;
        this._TextInfo.text = LanguageManager.Get(isMine ? "game.quan.you" : "game.quan.rival");
        if (!isMine) this.StartCoroutine(this.RivalRoutine());
    }

    protected virtual void SelectPit(int pit)
    {
        if (pit >= 0 && (!this.IsPlaying || !this._IsMyTurn || this._Board.Stones[pit] == 0)) return;

        this._Pit = pit;
        bool isShow = pit >= 0;
        this._Select.enabled = isShow;
        this._ArrowLeft.gameObject.SetActive(isShow);
        this._ArrowRight.gameObject.SetActive(isShow);
        if (!isShow) return;

        AudioManager.Play(SoundId.UI_CLICK);
        this._Select.rectTransform.anchoredPosition = this._PitPoints[pit];
        ((RectTransform)this._ArrowLeft.transform).anchoredPosition = this._PitPoints[pit] + new Vector2(-92f, -118f);
        ((RectTransform)this._ArrowRight.transform).anchoredPosition = this._PitPoints[pit] + new Vector2(92f, -118f);
    }

    protected virtual void Choose(int direction)
    {
        if (!this._IsMyTurn || this._Pit < 0) return;

        int pit = this._Pit;
        this._IsMyTurn = false;
        this.SelectPit(-1);
        this.StartCoroutine(this.SowRoutine(0, pit, direction));
    }

    protected virtual IEnumerator RivalRoutine()
    {
        yield return new WaitForSecondsRealtime(.9f);

        if (this._Board.TryChoose(1, this._RivalNoise, this._Random, out int pit, out int direction)) yield return this.SowRoutine(1, pit, direction);
        else this.StartTurn(true);
    }

    protected virtual IEnumerator SowRoutine(int side, int pit, int direction)
    {
        List<MandarinBoard.Beat> beats = new List<MandarinBoard.Beat>();
        this._Board.Sow(side, pit, direction, beats);

        foreach (MandarinBoard.Beat beat in beats)
        {
            switch (beat.Kind)
            {
                case MandarinBoard.BeatKind.PickUp:
                    this._View.Stones[beat.Pit] = 0;
                    AudioManager.Play(SoundId.POP, .5f);
                    break;

                case MandarinBoard.BeatKind.Drop:
                    this._View.Stones[beat.Pit]++;
                    AudioManager.Play(SoundId.STONE);
                    break;

                case MandarinBoard.BeatKind.Capture:
                    this._View.Stones[beat.Pit] = 0;
                    this._View.HasQuan[beat.Pit] = false;
                    AudioManager.Play(SoundId.COIN);
                    this.StartCoroutine(this.FloatText(beat.Pit, "+" + beat.Amount));
                    break;
            }

            this.DrawPit(beat.Pit);
            yield return new WaitForSecondsRealtime(beat.Kind == MandarinBoard.BeatKind.Capture ? .55f : this._DropTime);
        }

        this._View.CopyFrom(this._Board);
        this.DrawAll();
        this.ShowScores();
        yield return new WaitForSecondsRealtime(.35f);
        this.StartTurn(side == 1);
    }

    protected virtual IEnumerator FinishRoutine()
    {
        this._TextInfo.text = LanguageManager.Get("game.quan.over");
        yield return new WaitForSecondsRealtime(.9f);

        this._Board.CollectRest();
        this._View.CopyFrom(this._Board);
        this.DrawAll();
        this.ShowScores();
        this.EndRound();
    }

    // Thắng được hai sao, thắng đậm ba sao, thua sát nút vẫn được một sao
    protected override int GetStars(int score)
    {
        int lead = this._Board.Scores[0] - this._Board.Scores[1];
        return lead >= 14 ? 3 : lead > 0 ? 2 : lead >= -8 ? 1 : 0;
    }

    // =========================================================
    // VẼ
    // =========================================================

    protected virtual void ShowScores()
    {
        this.SetScore(Mathf.Max(0, this._Board.Scores[0]));
        this._TextRival.text = this._Board.Scores[1].ToString();
    }

    protected virtual void DrawAll()
    {
        for (int i = 0; i < MandarinBoard.PITS; i++) this.DrawPit(i);
    }

    protected virtual void DrawPit(int pit)
    {
        RectTransform root = this._PitRoots[pit];
        int need = Mathf.Min(this._View.Stones[pit], 14) + (this._View.HasQuan[pit] ? 1 : 0);

        while (root.childCount > need)
        {
            Transform extra = root.GetChild(root.childCount - 1);
            extra.SetParent(null);
            Destroy(extra.gameObject);
        }

        while (root.childCount < need) this.AddImage("Quan", null, Vector2.zero, 40f, root);

        System.Random place = new System.Random(pit * 97 + 13);
        for (int i = 0; i < need; i++)
        {
            Image image = root.GetChild(i).GetComponent<Image>();
            bool isQuan = this._View.HasQuan[pit] && i == 0;
            image.sprite = isQuan ? this._QuanSprite : this._StoneSprites[(pit * 5 + i) % this._StoneSprites.Count];

            float width = isQuan ? 92f : 36f;
            image.rectTransform.sizeDelta = new Vector2(width, width * image.sprite.rect.height / image.sprite.rect.width);

            // Xếp theo hình xoắn ốc cho khỏi chồng lên nhau, xê dịch nhẹ cho tự nhiên
            float angle = i * 2.399f + pit;
            float radius = isQuan ? 0f : 15f * Mathf.Sqrt(i + (this._View.HasQuan[pit] ? 5f : .4f));
            image.rectTransform.anchoredPosition = isQuan ? Vector2.up * 6f : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius + new Vector2(place.Next(-4, 5), place.Next(-4, 5));
        }

        int value = this._View.GetValue(pit);
        this._PitTexts[pit].text = value > 0 ? value.ToString() : "";
    }

    protected virtual IEnumerator FloatText(int pit, string content)
    {
        GameObject child = new GameObject("Diem", typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = 5 };
        child.transform.SetParent(this._Stage, false);
        TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
        text.font = this._Font;
        text.fontSize = 58f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, .93f, .35f);
        text.text = content;
        text.raycastTarget = false;

        for (float passed = 0f; passed < .9f; passed += DeltaTime)
        {
            text.rectTransform.anchoredPosition = this._PitPoints[pit] + Vector2.up * (30f + passed * 90f);
            text.alpha = Mathf.Clamp01(2f - passed * 2.2f);
            yield return null;
        }

        Destroy(child);
    }
}
