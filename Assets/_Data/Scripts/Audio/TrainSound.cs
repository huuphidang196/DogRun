using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tiếng tàu: chạy xình xịch to dần khi lại gần, hú còi lúc sắp vào ga và lúc rời ga, chuông leng keng ở chỗ gác chắn.
/// Chỉ nghe theo TrainController, không can thiệp vào cách tàu chạy.
/// </summary>
public class TrainSound : StandMonoBehaviour
{
    [SerializeField] protected TrainController _Train;
    [Tooltip("Chiều dài đoàn tàu, tính từ mũi lên trên")]
    [SerializeField] protected float _TrainLength = 34f;
    [SerializeField] protected List<Vector2> _Crossings = new List<Vector2>();

    [Header("Khoảng cách (to hết cỡ, tắt hẳn)")]
    [SerializeField] protected Vector2 _RunRange = new Vector2(10f, 60f);
    [SerializeField] protected Vector2 _HornRange = new Vector2(18f, 95f);
    [SerializeField] protected Vector2 _BellRange = new Vector2(5f, 34f);

    private AudioManager.SoundLoop _RunLoop;
    private AudioManager.SoundLoop _IdleLoop;
    private AudioManager.SoundLoop _BellLoop;
    private TrainState _LastState = TrainState.Waiting;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this._Train == null) this._Train = GetComponentInParent<TrainController>();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        StopLoop(ref this._RunLoop);
        StopLoop(ref this._IdleLoop);
        StopLoop(ref this._BellLoop);
    }

    protected virtual void Update()
    {
        if (this._Train == null || AudioManager.Instance == null) return;

        Vector2 nearest = this.GetNearestPoint();

        this.UpdateHorn(nearest);
        this.UpdateRun(nearest);
        this.UpdateBell();

        this._LastState = this._Train.State;
    }

    // Điểm gần player nhất trên thân tàu: đứng cạnh toa giữa vẫn nghe to như đứng cạnh đầu tàu
    protected virtual Vector2 GetNearestPoint()
    {
        Vector2 head = this._Train.transform.position;
        float y = Mathf.Clamp(AudioManager.GetListener().y, head.y, head.y + this._TrainLength);
        return new Vector2(head.x, y);
    }

    protected virtual void UpdateHorn(Vector2 nearest)
    {
        if (this._Train.State == this._LastState) return;

        bool isHorn = this._Train.State == TrainState.Approaching ||
                      (this._Train.State == TrainState.Leaving && this._LastState == TrainState.AtStation);

        if (isHorn) AudioManager.PlayAt(SoundId.TRAIN_HORN, nearest, this._HornRange.x, this._HornRange.y);
    }

    protected virtual void UpdateRun(Vector2 nearest)
    {
        TrainState state = this._Train.State;
        bool isRunning = state == TrainState.Approaching || state == TrainState.Leaving;

        this.UpdateLoop(ref this._RunLoop, isRunning, SoundId.TRAIN_RUN, nearest, this._RunRange);
        this.UpdateLoop(ref this._IdleLoop, state == TrainState.AtStation, SoundId.TRAIN_IDLE, nearest, this._BellRange);

        if (this._RunLoop == null) return;

        // Tàu càng nhanh nhịp bánh xe càng dồn
        float speed = Mathf.Clamp01(this._Train.Speed / 13f);
        this._RunLoop.SetPitch(Mathf.Lerp(.55f, 1f, speed));
        this._RunLoop.SetLevel(Mathf.Lerp(.35f, 1f, speed));
    }

    protected virtual void UpdateBell()
    {
        Vector2 listener = AudioManager.GetListener();
        Vector2 best = Vector2.zero;
        float bestDistance = float.MaxValue;
        bool isBusy = false;

        foreach (Vector2 crossing in this._Crossings)
        {
            if (!this._Train.IsTrackBusy(crossing.y)) continue;

            float distance = (crossing - listener).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = crossing;
            isBusy = true;
        }

        this.UpdateLoop(ref this._BellLoop, isBusy, SoundId.CROSSING_BELL, best, this._BellRange);
    }

    protected virtual void UpdateLoop(
        ref AudioManager.SoundLoop loop, bool isOn, string id, Vector2 position, Vector2 range)
    {
        if (!isOn)
        {
            StopLoop(ref loop);
            return;
        }

        if (loop == null || !loop.IsAlive) loop = AudioManager.Loop(id, null, position, range.x, range.y);
        loop?.SetPosition(position);
    }

    private static void StopLoop(ref AudioManager.SoundLoop loop)
    {
        loop?.Stop(.8f);
        loop = null;
    }
}
