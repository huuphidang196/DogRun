using System;
using UnityEngine;

/// <summary>
/// Chương 2 "Chờ bố về": hết cốt truyện bảy con chó thì mười nhiệm vụ của chương này lần lượt nối tiếp.
/// Đang chờ người chơi tới gặp mẹ mà họ nhận việc khác thì gác lại, làm xong việc kia sẽ nhắc tiếp.
/// </summary>
public class ChapterManager : Singleton<ChapterManager>
{
    [Tooltip("Xong một nhiệm vụ thì nghỉ chừng này giây rồi mới nhắc nhiệm vụ kế")]
    [SerializeField] protected float _RestTime = 25f;
    [SerializeField] protected float _FirstTime = 6f;
    [SerializeField] protected UIStoryPicture _Picture;
    [Tooltip("Tranh hiện khi xong nhiệm vụ cuối: bố về")]
    [SerializeField] protected Sprite _EndingPicture;
    [Tooltip("Người chỉ có mặt sau khi bố về")]
    [SerializeField] protected GameObject[] _AfterEnding;

    private float _Timer;

    public static event Action OnChapterDone;

    public QuestSO Next =>
        QuestManager.Instance.Quests.Find(x => x.Group == QuestGroup.Chapter && !Life.IsQuestDone(x.Id));

    public bool IsReady =>
        MissionManager.Instance != null && MissionManager.Instance.IsRunning && MissionManager.Instance.Phase == MissionPhase.Done;

    /// <summary>Đang làm nhiệm vụ của chương nhưng còn ở bước đầu (chưa nói chuyện với ai).</summary>
    private bool IsWaiting =>
        QuestManager.IsRunning && QuestManager.Instance.Run.Quest.Group == QuestGroup.Chapter && QuestManager.Instance.Run.StepIndex == 0;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Timer = this._FirstTime;
        QuestManager.OnFinished += this.HandleFinished;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        QuestManager.OnFinished -= this.HandleFinished;
    }

    protected virtual void Update()
    {
        bool isEnded = this.IsReady && this.Next == null;
        foreach (GameObject actor in this._AfterEnding)
            if (actor != null && actor.activeSelf != isEnded) actor.SetActive(isEnded);

        if (!this.IsReady || isEnded || GamePause.IsPaused || QuestManager.IsRunning || DogPack.ChaserCount > 0) return;

        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;

        this._Timer = this._RestTime;
        if (!QuestManager.Instance.Begin(this.Next)) return;

        AudioManager.Play(SoundId.JINGLE_LETTER);
        UIToast.ShowKey("chapter.next");
    }

    /// <summary>Nhường chỗ cho việc khác nếu nhiệm vụ chương 2 mới chỉ đang nhắc.</summary>
    public static void Suspend()
    {
        if (Instance != null && Instance.IsWaiting) QuestManager.Instance.Cancel();
    }

    protected virtual void HandleFinished(QuestRun run, int stars)
    {
        this._Timer = this._RestTime;
        if (run.Quest.Group != QuestGroup.Chapter || this.Next != null) return;

        if (this._Picture != null) this._Picture.Show(this._EndingPicture, "chapter.end.title", "chapter.end.text", null);
        OnChapterDone?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnChapterDone = null;
}
