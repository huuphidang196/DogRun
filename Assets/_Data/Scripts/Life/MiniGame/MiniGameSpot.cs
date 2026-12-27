using UnityEngine;

/// <summary>Chỗ trong làng để vào chơi một trò: sân đình tạt lon, gốc đa ô ăn quan, bãi đá bóng...</summary>
public class MiniGameSpot : StandMonoBehaviour
{
    [SerializeField] protected Interactable _Interactable;
    [SerializeField] protected string _GameId;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Interactable.Condition = () => !QuestManager.IsRunning || QuestManager.Instance.Run.StepIndex == 0;
        this._Interactable.OnUsed += this.Play;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Interactable.OnUsed -= this.Play;
    }

    protected virtual void Play() => MiniGameHub.Open(this._GameId);
}
