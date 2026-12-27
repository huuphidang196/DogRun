using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Màn chuyển cảnh: hai cánh cổng làng khép lại, cậu bé chạy trên thanh tiến độ có chó đuổi phía sau,
/// tải xong thì cổng mở ra. Gọi: UILoadingScreen.Load("Tên scene").
/// </summary>
public class UILoadingScreen : StandMonoBehaviour
{
    private const string PREFAB_PATH = "Prefab/UI_Loading";
    private const int TIP_COUNT = 7;

    private static UILoadingScreen _Current;
    public static bool IsLoading => _Current != null;

    [Header("Cánh cổng")]
    [SerializeField] protected RectTransform _DoorLeft;
    [SerializeField] protected RectTransform _DoorRight;
    [SerializeField] protected float _CloseTime = .5f;
    [SerializeField] protected float _OpenTime = .85f;

    [Header("Thanh tiến độ")]
    [SerializeField] protected CanvasGroup _Content;
    [SerializeField] protected RectTransform _Fill;
    [SerializeField] protected RectTransform _Runner;
    [SerializeField] protected float _BarWidth = 900f;
    [SerializeField] protected TMP_Text _TextTip;
    [Tooltip("Cổng đóng ít nhất chừng này giây, để người chơi kịp đọc mẹo")]
    [SerializeField] protected float _MinTime = 2f;

    private static int _TipIndex = -1;

    private RectTransform _Root;
    private float _Shown;

    public static void Load(string sceneName)
    {
        if (_Current != null) return;

        UILoadingScreen prefab = Resources.Load<UILoadingScreen>(PREFAB_PATH);
        if (prefab == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        _Current = Instantiate(prefab);
        DontDestroyOnLoad(_Current.gameObject);
        _Current.StartCoroutine(_Current.LoadRoutine(sceneName));
    }

    protected override void Awake()
    {
        base.Awake();

        this._Root = this._DoorLeft.parent as RectTransform;
        this._Content.alpha = 0f;
        this.SetProgress(0f);
    }

    protected virtual void OnDestroy()
    {
        if (_Current == this) _Current = null;
    }

    protected virtual IEnumerator LoadRoutine(string sceneName)
    {
        this.ShowTip();

        yield return this.MoveDoors(1f, 0f, this._CloseTime, true);
        AudioManager.Play(SoundId.DOOR_CLOSE);

        yield return this.FadeContent(1f);

        AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
        loading.allowSceneActivation = false;

        float time = 0f;
        while (loading.progress < .9f || time < this._MinTime || this._Shown < .88f)
        {
            time += Time.unscaledDeltaTime;

            // Thanh chạy theo tiến độ tải thật, nhưng không vượt quá nhịp thời gian tối thiểu
            float goal = Mathf.Min(loading.progress / .9f, time / this._MinTime) * .9f;
            this.SetProgress(Mathf.MoveTowards(this._Shown, goal, Time.unscaledDeltaTime * .8f));
            yield return null;
        }

        loading.allowSceneActivation = true;
        while (!loading.isDone) yield return null;

        // Chờ cảnh mới dựng xong (bản đồ tìm đường của chó, giao diện) rồi mới mở cổng
        while (this._Shown < 1f)
        {
            this.SetProgress(Mathf.MoveTowards(this._Shown, 1f, Mathf.Min(Time.unscaledDeltaTime, .05f) * .9f));
            yield return null;
        }

        yield return this.FadeContent(0f);

        AudioManager.Play(SoundId.DOOR_OPEN);
        yield return this.MoveDoors(0f, 1f, this._OpenTime, false);

        Destroy(this.gameObject);
    }

    protected virtual void ShowTip()
    {
        if (_TipIndex < 0) _TipIndex = Random.Range(0, TIP_COUNT);
        _TipIndex = (_TipIndex + 1) % TIP_COUNT;

        this._TextTip.text = LanguageManager.Get("load.tip" + (_TipIndex + 1));
    }

    protected virtual void SetProgress(float value)
    {
        this._Shown = value;
        this._Fill.sizeDelta = new Vector2(this._BarWidth * value, this._Fill.sizeDelta.y);
        this._Runner.anchoredPosition = new Vector2(this._BarWidth * value, this._Runner.anchoredPosition.y);
    }

    protected virtual IEnumerator FadeContent(float goal)
    {
        while (!Mathf.Approximately(this._Content.alpha, goal))
        {
            this._Content.alpha = Mathf.MoveTowards(this._Content.alpha, goal, Mathf.Min(Time.unscaledDeltaTime, .05f) * 5f);
            yield return null;
        }
    }

    // open: 0 = khép kín, 1 = mở hết
    protected virtual IEnumerator MoveDoors(float from, float to, float time, bool isSlam)
    {
        float timer = 0f;
        this.SetDoors(from);

        while (timer < time)
        {
            timer += Mathf.Min(Time.unscaledDeltaTime, .04f);
            float progress = Mathf.Clamp01(timer / time);
            float smooth = isSlam ? progress * progress : Mathf.SmoothStep(0f, 1f, progress);

            this.SetDoors(Mathf.Lerp(from, to, smooth));
            yield return null;
        }

        this.SetDoors(to);
    }

    protected virtual void SetDoors(float open)
    {
        Vector2 size = new Vector2(this._Root.rect.width * .5f + 6f, this._Root.rect.height + 8f);
        float offset = open * (size.x + 60f);

        this._DoorLeft.sizeDelta = size;
        this._DoorRight.sizeDelta = size;
        this._DoorLeft.anchoredPosition = new Vector2(-offset, 0f);
        this._DoorRight.anchoredPosition = new Vector2(offset, 0f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _Current = null;
}
