using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn mở đầu: cảnh sáng sớm trên đê hiện dần, logo rơi xuống, rồi tới các nút.
/// Bấm Chơi thì khung hình lướt tới cổng làng và vào game.
/// </summary>
public class BeginSceneManager : StandMonoBehaviour
{
    [SerializeField] protected string _GameScene = "Scene_AI_10";

    [Header("Cảnh")]
    [SerializeField] protected RectTransform _World;
    [Tooltip("Cổng làng nằm ở đâu trên khung hình (0..1), để lướt tới đúng chỗ")]
    [SerializeField] protected Vector2 _GatePoint = new Vector2(.8f, .38f);
    [SerializeField] protected float _ZoomScale = 1.5f;
    [SerializeField] protected float _ZoomTime = 1.1f;
    [SerializeField] protected CanvasGroup _Cover;

    [Header("Logo và nút")]
    [SerializeField] protected RectTransform _Logo;
    [SerializeField] protected CanvasGroup _LogoGroup;
    [SerializeField] protected CanvasGroup _Buttons;
    [SerializeField] protected Button _ButtonContinue;
    [SerializeField] protected Button _ButtonNew;
    [SerializeField] protected TMP_Text _TextNew;
    [Tooltip("Có game đang chơi dở thì phải bấm Chơi mới hai lần trong khoảng này, tránh lỡ tay xoá")]
    [SerializeField] protected float _ConfirmTime = 3f;

    private float _ConfirmTimer;
    private bool _IsLeaving;
    private bool _HasSave;

    protected override void Awake()
    {
        base.Awake();

        this._Cover.alpha = 1f;
        this._LogoGroup.alpha = 0f;
        this._Buttons.alpha = 0f;
        this._Buttons.interactable = false;
    }

    protected override void Start()
    {
        base.Start();

        // Trong game mặc định bật "Đi chậm khi đẩy nhẹ", bảng Cài đặt ở đây cũng phải hiện đúng như vậy
        GameSettings.WalkSlowDefault = true;

        this._HasSave = SaveManager.HasSave;
        this._ButtonContinue.gameObject.SetActive(this._HasSave);
        this._ButtonContinue.onClick.AddListener(this.ClickContinue);
        this._ButtonNew.onClick.AddListener(this.ClickNew);
        this.RefreshNewText();

        AudioManager.PlayMusic(SoundId.MUSIC_BEGIN, 1.5f);
        this.StartCoroutine(this.IntroRoutine());
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        LanguageManager.OnLanguageChanged += this.RefreshNewText;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        LanguageManager.OnLanguageChanged -= this.RefreshNewText;
    }

    protected virtual void Update()
    {
        if (this._ConfirmTimer <= 0f) return;

        this._ConfirmTimer -= Time.unscaledDeltaTime;
        if (this._ConfirmTimer <= 0f) this.RefreshNewText();
    }

    // =========================================================
    // HIỆN CẢNH
    // =========================================================

    protected virtual IEnumerator IntroRoutine()
    {
        // Từ trong game quay ra: chờ cổng loading mở hết
        while (UILoadingScreen.IsLoading) yield return null;

        AudioManager.Play(SoundId.ROOSTER);
        yield return this.Fade(this._Cover, 0f, .9f);

        yield return this.DropLogo();
        yield return this.Fade(this._Buttons, 1f, .35f);
        this._Buttons.interactable = true;
    }

    protected virtual IEnumerator DropLogo()
    {
        const float TIME = .75f;
        Vector2 home = this._Logo.anchoredPosition;
        float timer = 0f;

        while (timer < TIME)
        {
            timer += Mathf.Min(Time.unscaledDeltaTime, .04f);
            float progress = Mathf.Clamp01(timer / TIME);

            // Rơi xuống rồi nảy lên hai nhịp nhỏ dần
            float left = 1f - progress;
            float bounce = left * left * Mathf.Abs(Mathf.Cos(progress * Mathf.PI * 2.5f));

            this._LogoGroup.alpha = Mathf.Clamp01(progress * 4f);
            this._Logo.anchoredPosition = home + Vector2.up * 420f * bounce;
            yield return null;
        }

        this._Logo.anchoredPosition = home;
    }

    protected virtual IEnumerator Fade(CanvasGroup group, float goal, float time)
    {
        while (!Mathf.Approximately(group.alpha, goal))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, goal, Mathf.Min(Time.unscaledDeltaTime, .05f) / time);
            yield return null;
        }
    }

    // =========================================================
    // NÚT
    // =========================================================

    protected virtual void RefreshNewText()
    {
        this._TextNew.text = LanguageManager.Get(this._HasSave ? "begin.new" : "begin.play");
    }

    protected virtual void ClickContinue() => this.Leave();

    protected virtual void ClickNew()
    {
        if (this._HasSave && this._ConfirmTimer <= 0f)
        {
            this._ConfirmTimer = this._ConfirmTime;
            this._TextNew.text = LanguageManager.Get("begin.sure");
            return;
        }

        SaveManager.Delete();
        this.Leave();
    }

    protected virtual void Leave()
    {
        if (this._IsLeaving) return;

        this._IsLeaving = true;
        this._Buttons.interactable = false;
        this.StartCoroutine(this.LeaveRoutine());
    }

    // Lướt tới cổng làng, cổng loading khép lại đúng lúc khung hình vừa tới nơi
    protected virtual IEnumerator LeaveRoutine()
    {
        AudioManager.PlayMusic(null, 1.6f);

        Vector2 size = (this._World.parent as RectTransform).rect.size;
        Vector2 gate = new Vector2((this._GatePoint.x - .5f) * size.x, (this._GatePoint.y - .5f) * size.y);
        float timer = 0f;
        bool isLoading = false;

        while (timer < this._ZoomTime)
        {
            timer += Mathf.Min(Time.unscaledDeltaTime, .04f);
            float progress = Mathf.SmoothStep(0f, 1f, timer / this._ZoomTime);
            float scale = Mathf.Lerp(1f, this._ZoomScale, progress);

            this._World.localScale = Vector3.one * scale;
            this._World.anchoredPosition = -gate * (scale - 1f) * .9f;
            this._LogoGroup.alpha = 1f - progress * 1.6f;
            this._Buttons.alpha = 1f - progress * 2.4f;

            if (!isLoading && timer > this._ZoomTime * .55f)
            {
                isLoading = true;
                UILoadingScreen.Load(this._GameScene);
            }

            yield return null;
        }

        if (!isLoading) UILoadingScreen.Load(this._GameScene);
    }
}
