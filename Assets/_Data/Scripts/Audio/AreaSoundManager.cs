using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Âm thanh của một khu: nhạc nền riêng và không khí riêng.</summary>
[Serializable]
public class SoundZone
{
    public string Name;
    public Rect Area;
    [Tooltip("Id nhạc nền khi player ở trong khu. Để trống thì giữ nhạc trong làng")]
    public string MusicId;
    [Tooltip("Id tiếng không khí, to dần khi lại gần khu")]
    public string AmbienceId;
    [Range(0f, 1f)] public float AmbienceVolume = 1f;
    [Tooltip("Cách mép khu chừng này thì tắt hẳn tiếng không khí")]
    public float FadeDistance = 20f;
}

/// <summary>
/// Chọn nhạc và tiếng không khí theo chỗ player đang đứng.
/// Bị chó đuổi thì nhạc đuổi lấn át mọi khu, thoát rồi vài giây mới trở lại nhạc cũ để không bị giật qua lại.
/// </summary>
public class AreaSoundManager : StandMonoBehaviour
{
    [SerializeField] protected List<SoundZone> _Zones = new List<SoundZone>();
    [SerializeField, Range(0f, 1f)] protected float _VillageAmbience = .8f;

    [Tooltip("Ra khỏi khu quá chừng này unit thì mới đổi lại nhạc trong làng")]
    [SerializeField] protected float _LeaveDistance = 5f;
    [Tooltip("Hết bị đuổi chừng này giây thì mới tắt nhạc đuổi")]
    [SerializeField] protected float _ChaseHoldTime = 3f;

    private readonly Dictionary<SoundZone, AudioManager.SoundLoop> _Loops =
        new Dictionary<SoundZone, AudioManager.SoundLoop>();

    private AudioManager.SoundLoop _VillageLoop;
    private SoundZone _Current;
    private float _ChaseTimer;

    protected virtual void Update()
    {
        if (AudioManager.Instance == null || PlayerCtrl.Instance == null) return;

        Vector2 player = PlayerCtrl.Instance.transform.position;

        this.UpdateAmbience(player);
        this.UpdateMusic(player);
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        this._VillageLoop?.Stop();
        this._VillageLoop = null;

        foreach (AudioManager.SoundLoop loop in this._Loops.Values) loop?.Stop();
        this._Loops.Clear();
    }

    // =========================================================
    // KHÔNG KHÍ
    // =========================================================

    protected virtual void UpdateAmbience(Vector2 player)
    {
        float strongest = 0f;

        foreach (SoundZone zone in this._Zones)
        {
            if (string.IsNullOrEmpty(zone.AmbienceId)) continue;

            float level = 1f - Mathf.Clamp01(GetDistance(zone.Area, player) / Mathf.Max(.1f, zone.FadeDistance));
            level *= level;
            strongest = Mathf.Max(strongest, level);

            this.UpdateLoop(zone, level);
        }

        if (this._VillageLoop == null || !this._VillageLoop.IsAlive)
            this._VillageLoop = AudioManager.LoopFlat(SoundId.AMB_VILLAGE, this._VillageAmbience);

        // Đứng giữa một khu có tiếng riêng thì tiếng chung của làng lùi lại phía sau
        this._VillageLoop?.SetLevel(Mathf.Lerp(1f, .3f, strongest), 1.5f);
    }

    protected virtual void UpdateLoop(SoundZone zone, float level)
    {
        this._Loops.TryGetValue(zone, out AudioManager.SoundLoop loop);
        bool isAlive = loop != null && loop.IsAlive;

        if (level <= 0f)
        {
            if (isAlive) loop.Stop(.6f);
            this._Loops.Remove(zone);
            return;
        }

        if (!isAlive)
        {
            loop = AudioManager.LoopFlat(zone.AmbienceId, zone.AmbienceVolume);
            if (loop == null) return;
            this._Loops[zone] = loop;
        }

        loop.SetLevel(level, 1.5f);
    }

    // =========================================================
    // NHẠC
    // =========================================================

    protected virtual void UpdateMusic(Vector2 player)
    {
        this._ChaseTimer = DogPack.ChaserCount > 0
            ? this._ChaseHoldTime
            : this._ChaseTimer - Time.deltaTime;

        if (this._ChaseTimer > 0f)
        {
            AudioManager.PlayMusic(SoundId.MUSIC_CHASE, .5f);
            return;
        }

        this.UpdateCurrentZone(player);

        string music = this._Current != null && !string.IsNullOrEmpty(this._Current.MusicId)
            ? this._Current.MusicId
            : DayLight.Instance != null && DayPeriods.Now == DayPeriod.Evening ? SoundId.MUSIC_EVENING : SoundId.MUSIC_VILLAGE;

        AudioManager.PlayMusic(music, 2f);
    }

    protected virtual void UpdateCurrentZone(Vector2 player)
    {
        foreach (SoundZone zone in this._Zones)
        {
            if (string.IsNullOrEmpty(zone.MusicId) || !zone.Area.Contains(player)) continue;

            this._Current = zone;
            return;
        }

        if (this._Current != null && GetDistance(this._Current.Area, player) > this._LeaveDistance)
            this._Current = null;
    }

    public static float GetDistance(Rect area, Vector2 point)
    {
        float x = Mathf.Max(area.xMin - point.x, 0f, point.x - area.xMax);
        float y = Mathf.Max(area.yMin - point.y, 0f, point.y - area.yMax);
        return Mathf.Sqrt(x * x + y * y);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        foreach (SoundZone zone in this._Zones)
        {
            Gizmos.color = new Color(1f, .4f, .8f, 1f);
            Gizmos.DrawWireCube(zone.Area.center, zone.Area.size);
            Gizmos.color = new Color(1f, .4f, .8f, .35f);
            Gizmos.DrawWireCube(zone.Area.center, zone.Area.size + Vector2.one * zone.FadeDistance * 2f);
        }
    }
}
