using UnityEngine;

/// <summary>
/// Hết cốt truyện, lại gần một con chó trong sân thì được nghe chuyện của nó (một nhiệm vụ).
/// Làm xong chuyện của con nào thì rủ được con đó đi cùng. Gắn cạnh DogObjCtrl.
/// </summary>
public class DogFriend : StandMonoBehaviour
{
    [SerializeField] protected DogObjCtrl _Dog;
    [SerializeField] protected Interactable _Interactable;
    [SerializeField] protected SpriteRenderer _Mark;
    [Tooltip("Id nhiệm vụ kể chuyện con này")]
    [SerializeField] protected string _QuestId;

    public DogObjCtrl Dog => this._Dog;
    public string QuestId => this._QuestId;
    public string Kind => this._Dog.DogConfig.DogType.ToString();
    public bool IsFriend => Life.IsQuestDone(this._QuestId);

    private bool IsCalm =>
        MissionManager.Instance != null && MissionManager.Instance.Phase == MissionPhase.Done && !DogHunger.IsActive;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Interactable.Condition = this.CanUse;
        this._Interactable.Label = () => LanguageManager.Get(!this.IsFriend ? "act.dogstory" : CompanionManager.IsCompanion(this.Kind) ? "act.dogstay" : "act.dogcome");
        this._Interactable.OnUsed += this.Use;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Interactable.OnUsed -= this.Use;
    }

    protected virtual bool CanUse()
    {
        if (!this.IsCalm) return false;
        return this.IsFriend ? CompanionManager.Instance != null : !QuestManager.IsRunning || QuestManager.Instance.Run.StepIndex == 0;
    }

    protected virtual void Use()
    {
        if (this.IsFriend)
        {
            CompanionManager.Instance.Toggle(this.Kind);
            return;
        }

        QuestSO quest = QuestManager.Instance.Find(this._QuestId);
        if (quest == null) return;

        if (!quest.IsOpenNow)
        {
            UIToast.Show(string.Format(LanguageManager.Get("quest.hours"), (int)quest.Hours.x));
            return;
        }

        ChapterManager.Suspend();
        if (!QuestManager.Instance.Begin(quest)) UIToast.ShowKey("board.busy");
    }

    protected virtual void Update()
    {
        if (this._Mark == null) return;

        bool isShow = this.IsCalm && !this.IsFriend && !QuestManager.IsWorking;
        if (this._Mark.enabled != isShow) this._Mark.enabled = isShow;
        if (isShow) this._Mark.transform.localPosition = new Vector3(0f, 1.75f + .1f * Mathf.Sin(Time.time * 4f), 0f);
    }
}
