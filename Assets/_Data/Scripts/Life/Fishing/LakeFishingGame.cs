using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public enum FishPhase
{
    None,       // chưa câu
    Waiting,    // chờ cá
    Nibble,     // phao nhấp giả: chưa được giật
    Bite,       // phao chìm: giật ngay
    Tug,        // giằng co với cá to
    Celebrate   // câu được, đang ăn mừng
}

public enum FishMiss { TooEarly, TooLate, LineBroke }

/// <summary>
/// Phần câu cá bản mới của LakeFishingManager. Chỉ chạy khi ô _Game có gắn FishingGameSO.
/// </summary>
public partial class LakeFishingManager
{
    [Header("Bản mới: giật cần, mồi, mười loài cá (để trống thì câu tự động như cũ)")]
    [SerializeField] protected FishingGameSO _Game;

    public static event Action<FishSO, int> OnCaught;
    public static event Action<FishMiss> OnMissed;

    private Coroutine _GameRoutine;
    private bool _IsPulled;
    private bool _IsEscaped;
    private const float IDLE_TIME = 8f;

    public bool IsGame => this._Game != null;
    public FishingGameSO Game => this._Game;
    public FishPhase Phase { get; private set; } = FishPhase.None;
    public FishSO CurrentFish { get; private set; }

    /// <summary>Người chơi đang giữ nút kéo.</summary>
    public bool IsHolding { get; set; }
    /// <summary>Dây căng 0..1, đầy là đứt (cần siêu cấp thì không đứt).</summary>
    public float Strain { get; private set; }
    /// <summary>Kéo cá vào bờ được bao nhiêu 0..1.</summary>
    public float Haul { get; private set; }
    public bool IsStruggling { get; private set; }

    public static bool HasSuperRod =>
        PlayerCtrl.Instance != null && PlayerCtrl.Instance.PlayerInventory.HasItem(ItemType.AdvancedFishingRod);

    /// <summary>Bấm nút giật.</summary>
    public virtual void Pull()
    {
        if (this.Phase == FishPhase.Waiting || this.Phase == FishPhase.Nibble || this.Phase == FishPhase.Bite) this._IsPulled = true;
    }

    /// <summary>Móc một gói mồi siêu đỉnh. Trả về false nếu trong túi không có.</summary>
    public virtual bool HookBait()
    {
        if (!this.IsGame || Life.Data.BaitCasts > 0) return false;
        if (!PlayerCtrl.Instance.PlayerInventory.RemoveItem(ItemType.SuperFishingBait)) return false;

        Life.Data.BaitCasts = this._Game.BaitCasts;
        Life.Save();
        return true;
    }

    protected virtual void StartGame()
    {
        this.StopGame();
        PlayerCtrl.Instance.transform.position = this._Pos_Player_Fishing;
        this._GameRoutine = this.StartCoroutine(this.GameRoutine());
    }

    protected virtual void StopGame()
    {
        if (this._GameRoutine != null) this.StopCoroutine(this._GameRoutine);
        this._GameRoutine = null;
        this.Phase = FishPhase.None;
        this.IsHolding = false;
        this._IsPulled = false;
        this._isCatching = false;
    }

    protected virtual IEnumerator GameRoutine()
    {
        while (true)
        {
            bool hasBait = Life.Data.BaitCasts > 0;
            FishSO fish = this.PickFish(hasBait);
            float wait = this._fishingConfigSO.RandomWaitTime * this._Game.WaitScale * (hasBait ? this._Game.BaitWaitScale : 1f);

            this.CurrentFish = fish;

            // Một lượt có thể phải chờ vài bận vì giật sớm hay giật trễ, vẫn là con cá đó
            bool isHooked = false;
            while (!isHooked)
            {
                yield return this.WaitRoutine(wait);
                wait = Random.Range(this._Game.RetryWait.x, this._Game.RetryWait.y);
                if (this.Phase != FishPhase.Bite) continue;

                isHooked = this._IsPulled;
                if (!isHooked) this.Miss(FishMiss.TooLate);
            }

            if (hasBait) Life.Data.BaitCasts--;
            Life.Changed();

            if (fish.Group != FishGroup.Small)
            {
                yield return this.TugRoutine(fish);

                if (this.Haul < 1f)
                {
                    this.Miss(this._IsEscaped ? FishMiss.TooLate : FishMiss.LineBroke);
                    yield return new WaitForSeconds(1.2f);
                    continue;
                }
            }

            yield return this.CelebrateRoutine(fish);
        }
    }

    protected virtual void Miss(FishMiss miss)
    {
        OnMissed?.Invoke(miss);
        UIToast.ShowKey(miss == FishMiss.TooEarly ? "fish.early" : miss == FishMiss.TooLate ? "fish.late" : "fish.broke");
        AudioManager.Play(miss == FishMiss.LineBroke ? SoundId.SNAP : SoundId.SPLASH);
    }

    // =========================================================
    // CHỜ CÁ
    // =========================================================

    protected virtual IEnumerator WaitRoutine(float wait)
    {
        int nibbles = Random.Range(this._Game.Nibbles.x, this._Game.Nibbles.y + 1);
        this.Phase = FishPhase.Waiting;
        this._IsPulled = false;

        float quiet = Mathf.Max(1.5f, wait - nibbles * (this._Game.NibbleTime + this._Game.NibbleGap.y));
        yield return this.Quiet(quiet);
        if (this.Phase == FishPhase.None) yield break;

        for (int i = 0; i < nibbles; i++)
        {
            this.Phase = FishPhase.Nibble;
            AudioManager.Play(SoundId.NIBBLE);
            yield return this.Quiet(this._Game.NibbleTime);
            if (this.Phase == FishPhase.None) yield break;

            this.Phase = FishPhase.Waiting;
            yield return this.Quiet(Random.Range(this._Game.NibbleGap.x, this._Game.NibbleGap.y));
            if (this.Phase == FishPhase.None) yield break;
        }

        this.Phase = FishPhase.Bite;
        this._IsPulled = false;
        AudioManager.Play(SoundId.FISH_BITE);
        GameSettings.Tap(70);

        for (float time = 0f; time < this._Game.BiteTime && !this._IsPulled; time += Time.deltaTime) yield return null;
    }

    // Chờ yên time giây. Lỡ giật thì cá chạy mất: Phase về None để vòng ngoài chờ lại
    protected virtual IEnumerator Quiet(float time)
    {
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            if (this._IsPulled)
            {
                this._IsPulled = false;

                // Vừa thả câu xong mà bấm thì thôi không tính
                if (this.Phase == FishPhase.Waiting && passed < .6f) { yield return null; continue; }

                this.Miss(FishMiss.TooEarly);
                this.Phase = FishPhase.None;
                yield break;
            }

            yield return null;
        }
    }

    protected virtual FishSO PickFish(bool hasBait)
    {
        float hour = GameClock.Instance != null ? GameClock.Instance.Hour + GameClock.Instance.Minute / 60f : 12f;
        float roll = Random.value;
        float rare = hasBait ? this._Game.BaitRareChance : this._Game.RareChance;

        FishGroup group = roll < rare ? FishGroup.Rare : roll < rare + this._Game.BigChance ? FishGroup.Big : FishGroup.Small;
        return this.PickFrom(group, hour) ?? this.PickFrom(FishGroup.Small, hour) ?? this._Game.Fishes[0];
    }

    protected virtual FishSO PickFrom(FishGroup group, float hour)
    {
        List<FishSO> list = this._Game.Fishes.FindAll(x => x.Group == group && x.IsAwake(hour));
        float total = 0f;
        foreach (FishSO fish in list) total += fish.Weight;

        float roll = Random.value * total;
        foreach (FishSO fish in list)
        {
            roll -= fish.Weight;
            if (roll <= 0f) return fish;
        }

        return list.Count > 0 ? list[0] : null;
    }

    // =========================================================
    // GIẰNG CO
    // =========================================================

    protected virtual IEnumerator TugRoutine(FishSO fish)
    {
        bool isSuper = HasSuperRod;
        float scale = isSuper ? this._Game.SuperRodScale : 1f;
        float phaseLeft = Random.Range(this._Game.TiredTime.x, this._Game.TiredTime.y);

        float idle = 0f;
        this._IsEscaped = false;
        this.Phase = FishPhase.Tug;
        this.Strain = .25f;
        this.Haul = .15f;
        this.IsStruggling = false;
        this.IsHolding = false;

        while (this.Haul < 1f)
        {
            float time = Time.deltaTime;
            phaseLeft -= time;

            if (phaseLeft <= 0f)
            {
                this.IsStruggling = !this.IsStruggling;
                Vector2 range = this.IsStruggling ? this._Game.StruggleTime : this._Game.TiredTime;
                phaseLeft = Random.Range(range.x, range.y) * (this.IsStruggling ? fish.Strength : 1f);
                if (this.IsStruggling) AudioManager.Play(SoundId.SPLASH, .7f);
            }

            if (this.IsHolding)
            {
                this.Haul += this.IsStruggling ? 0f : this._Game.HaulSpeed / fish.Strength * time;
                this.Strain += (this.IsStruggling ? this._Game.StrainSpeed * fish.Strength : this._Game.HoldStrain) * scale * time;
            }
            else
            {
                this.Haul = Mathf.Max(.02f, this.Haul - this._Game.SlipSpeed * (this.IsStruggling ? 1.6f : .5f) * time);
                this.Strain -= this._Game.RelaxSpeed * time;
            }

            // Buông tay luôn thì một lúc sau cá sổng mất, không giằng co mãi
            idle = this.IsHolding ? 0f : idle + time;
            if (idle > IDLE_TIME)
            {
                this._IsEscaped = true;
                yield break;
            }

            this.Strain = Mathf.Clamp(this.Strain, 0f, isSuper ? .96f : 1f);
            if (this.Strain >= 1f) yield break;

            yield return null;
        }

        this.Haul = 1f;
    }

    // =========================================================
    // CÂU ĐƯỢC
    // =========================================================

    protected virtual IEnumerator CelebrateRoutine(FishSO fish)
    {
        int amount = Random.Range(fish.Count.x, fish.Count.y + 1);

        this.Phase = FishPhase.Celebrate;
        this._isCatching = true;
        this._isBigCatch = fish.Group != FishGroup.Small || amount >= this._BigCatchMinFish;
        this._panelClosed = false;

        yield return new WaitForSeconds(this._isBigCatch ? this._CelebrateBigTime : this._CelebrateTime);

        this.GiveFish(fish, amount);

        for (float waited = 0f; !this._panelClosed && waited < this._PanelWaitMax; waited += Time.deltaTime) yield return null;

        this._isCatching = false;
        this.Phase = FishPhase.Waiting;
        yield return new WaitForSeconds(.3f);
    }

    protected virtual void GiveFish(FishSO fish, int amount)
    {
        bool isNew = Life.AddCount(Life.Data.Fish, fish.Id, amount) == amount;

        // Bảng "Câu được" nghe sự kiện này để hiện đúng con cá
        OnCaught?.Invoke(fish, amount);

        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        if (fish.Group == FishGroup.Small) inventory.AddItem(ItemType.Fish, amount);
        else if (fish.Group == FishGroup.Big) inventory.AddItem(ItemType.BigFish, amount);

        if (isNew && !string.IsNullOrEmpty(fish.MemoryId)) MemoryBook.Add(fish.MemoryId, true);
        Life.Changed();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetGameStatics()
    {
        OnCaught = null;
        OnMissed = null;
    }
}
