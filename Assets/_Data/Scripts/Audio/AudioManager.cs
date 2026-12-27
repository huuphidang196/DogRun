using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phát mọi âm thanh trong game, sống xuyên suốt các cảnh.
/// - Nhạc nền: hai nguồn đổi chỗ cho nhau để chuyển bài mượt.
/// - Tiếng trong làng: to nhỏ theo khoảng cách tới player, lệch trái phải theo hướng.
/// - Âm lượng lấy từ GameSettings (thanh kéo và công tắc trong Cài đặt).
/// Scene không có AudioManager thì mọi lời gọi được bỏ qua.
/// </summary>
[DefaultExecutionOrder(-80)]
public class AudioManager : Singleton<AudioManager>


{
    private const string LIBRARY_PATH = "SO/Audio/AudioLibrary";
    private const int VOICE_COUNT = 24;

    // Lệch ngang chừng này unit thì nghe rõ một bên tai
    private const float PAN_DISTANCE = 16f;
    private const float PAN_MAX = .7f;

    // Đang mở bảng thì tiếng trong làng nhỏ lại, nhạc nhỏ đi một chút
    private const float PAUSE_WORLD = .22f;
    private const float PAUSE_MUSIC = .7f;

    [SerializeField] protected AudioLibrarySO _Library;

    /// <summary>Một nguồn phát đang dùng.</summary>
    private class Voice
    {
        public AudioSource Source;
        public string Id;
        public int Ticket;          // đổi mỗi lần dùng lại, để SoundLoop cũ không điều khiển nhầm tiếng mới
        public bool IsWorld;
        public Transform Follow;
        public Vector2 Position;
        public float Near;
        public float Far;
        public float Volume;
        public float Level;         // 0..1 do SoundLoop chỉnh
        public float LevelGoal;
        public float LevelSpeed;
        public bool IsStopping;
    }

    /// <summary>Tay cầm của một tiếng phát lặp: chỉnh to nhỏ, dừng.</summary>
    public class SoundLoop
    {
        private readonly AudioManager _Manager;
        private readonly int _VoiceIndex;
        private readonly int _Ticket;

        internal SoundLoop(AudioManager manager, int voiceIndex, int ticket)
        {
            this._Manager = manager;
            this._VoiceIndex = voiceIndex;
            this._Ticket = ticket;
        }

        private Voice Find()
        {
            if (this._Manager == null) return null;
            Voice voice = this._Manager._Voices[this._VoiceIndex];
            return voice.Ticket == this._Ticket ? voice : null;
        }

        public bool IsAlive
        {
            get
            {
                Voice voice = this.Find();
                return voice != null && !voice.IsStopping;
            }
        }

        public void SetLevel(float level, float speed = 3f)
        {
            Voice voice = this.Find();
            if (voice == null || voice.IsStopping) return;

            voice.LevelGoal = Mathf.Clamp01(level);
            voice.LevelSpeed = speed;
        }

        public void SetPitch(float pitch)
        {
            Voice voice = this.Find();
            if (voice != null) voice.Source.pitch = pitch;
        }

        public void SetPosition(Vector2 position)
        {
            Voice voice = this.Find();
            if (voice != null) voice.Position = position;
        }

        public void Stop(float fadeTime = .3f)
        {
            Voice voice = this.Find();
            if (voice == null) return;

            voice.LevelGoal = 0f;
            voice.LevelSpeed = 1f / Mathf.Max(.02f, fadeTime);
            voice.IsStopping = true;
        }
    }

    private readonly List<Voice> _Voices = new List<Voice>();
    private readonly AudioSource[] _Music = new AudioSource[2];
    private readonly float[] _MusicLevel = new float[2];
    private readonly float[] _MusicVolume = new float[2];
    private int _MusicIndex;
    private string _MusicId;
    private bool _IsMusicHeld;
    private float _MusicFade = 1f;
    private float _PauseWorld = 1f;
    private float _PauseMusic = 1f;
    private int _NextTicket;

    public string CurrentMusic => this._MusicId;

    // =========================================================
    // KHỞI TẠO
    // =========================================================

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        this.transform.SetParent(null);
        DontDestroyOnLoad(this.gameObject);

        if (this._Library == null) this._Library = Resources.Load<AudioLibrarySO>(LIBRARY_PATH);

        for (int i = 0; i < this._Music.Length; i++) this._Music[i] = this.CreateSource("Music_" + i, true);
        for (int i = 0; i < VOICE_COUNT; i++) this._Voices.Add(new Voice { Source = this.CreateSource("Voice_" + i, false) });
    }

    protected virtual AudioSource CreateSource(string sourceName, bool isLoop)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(this.transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = isLoop;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        return source;
    }

    // =========================================================
    // GỌI TỪ NƠI KHÁC
    // =========================================================

    /// <summary>Tiếng không có vị trí: giao diện, nhạc ngắn, hành động của chính player.</summary>
    public static void Play(string id, float volume = 1f)
    {
        if (Instance != null) Instance.StartVoice(id, null, Vector2.zero, 0f, 0f, volume, false, false);
    }

    /// <summary>Tiếng phát ra ở một chỗ trong làng. near: to hết cỡ, far: tắt hẳn.</summary>
    public static void PlayAt(string id, Vector2 position, float near, float far, float volume = 1f, float pitch = 1f)
    {
        if (Instance != null) Instance.StartVoice(id, null, position, near, far, volume, true, false, pitch);
    }

    /// <summary>Như PlayAt nhưng đi theo một object (chó vừa chạy vừa sủa).</summary>
    public static void PlayFollow(string id, Transform follow, float near, float far, float volume = 1f, float pitch = 1f)
    {
        if (Instance != null && follow != null)
            Instance.StartVoice(id, follow, follow.position, near, far, volume, true, false, pitch);
    }

    /// <summary>Tiếng lặp gắn với một object hoặc một vị trí. Nhớ gọi Stop khi không cần nữa.</summary>
    public static SoundLoop Loop(string id, Transform follow, Vector2 position, float near, float far, float volume = 1f)
    {
        return Instance == null ? null : Instance.StartVoice(id, follow, position, near, far, volume, true, true);
    }

    /// <summary>Tiếng lặp không có vị trí (không khí của một khu), to nhỏ do nơi gọi tự chỉnh bằng SetLevel.</summary>
    public static SoundLoop LoopFlat(string id, float volume = 1f)
    {
        return Instance == null ? null : Instance.StartVoice(id, null, Vector2.zero, 0f, 0f, volume, false, true);
    }

    public static void PlayMusic(string id, float fadeTime = 1.2f)
    {
        if (Instance != null && !Instance._IsMusicHeld) Instance.ChangeMusic(id, fadeTime);
    }

    /// <summary>Giữ một bài cho tới khi gọi ReleaseMusic: lúc chơi trò chơi thì nhạc của khu không chen vào.</summary>
    public static void HoldMusic(string id, float fadeTime = 1.2f)
    {
        if (Instance == null) return;

        Instance._IsMusicHeld = true;
        Instance.ChangeMusic(id, fadeTime);
    }

    public static void ReleaseMusic()
    {
        if (Instance != null) Instance._IsMusicHeld = false;
    }

    /// <summary>Đang có bao nhiêu tiếng này cùng phát (để cả bầy không sủa chồng lên nhau).</summary>
    public static int CountPlaying(string id)
    {
        if (Instance == null) return 0;

        int count = 0;
        foreach (Voice voice in Instance._Voices)
            if (voice.Id == id && voice.Source.isPlaying) count++;

        return count;
    }

    // =========================================================
    // NHẠC NỀN
    // =========================================================

    protected virtual void ChangeMusic(string id, float fadeTime)
    {
        if (this._MusicId == id) return;

        this._MusicId = id;
        this._MusicFade = Mathf.Max(.05f, fadeTime);

        AudioLibrarySO.SoundEntry entry = this._Library != null ? this._Library.Get(id) : null;
        this._MusicIndex = 1 - this._MusicIndex;
        AudioSource source = this._Music[this._MusicIndex];

        if (entry == null || entry.Clips.Count == 0)
        {
            source.Stop();
            source.clip = null;
            return;
        }

        source.clip = entry.Clips[Random.Range(0, entry.Clips.Count)];
        source.volume = 0f;
        this._MusicVolume[this._MusicIndex] = entry.Volume;
        this._MusicLevel[this._MusicIndex] = 0f;
        source.Play();
    }

    protected virtual void UpdateMusic(float deltaTime)
    {
        for (int i = 0; i < this._Music.Length; i++)
        {
            AudioSource source = this._Music[i];
            bool isCurrent = i == this._MusicIndex && !string.IsNullOrEmpty(this._MusicId);

            this._MusicLevel[i] = Mathf.MoveTowards(this._MusicLevel[i], isCurrent ? 1f : 0f, deltaTime / this._MusicFade);

            if (this._MusicLevel[i] <= 0f && !isCurrent)
            {
                if (source.isPlaying) source.Stop();
                continue;
            }

            // Chuyển bài theo đường cong công suất đều để giữa chừng không bị hụt tiếng
            source.volume = Mathf.Sin(this._MusicLevel[i] * Mathf.PI * .5f) *
                            this._MusicVolume[i] * this._PauseMusic * GameSettings.MusicLevel;
        }
    }

    // =========================================================
    // HIỆU ỨNG
    // =========================================================

    private SoundLoop StartVoice(
        string id, Transform follow, Vector2 position, float near, float far,
        float volume, bool isWorld, bool isLoop, float pitch = 1f)
    {
        AudioLibrarySO.SoundEntry entry = this._Library != null ? this._Library.Get(id) : null;
        if (entry == null || entry.Clips.Count == 0) return null;

        // Tiếng một lần mà ở quá xa thì khỏi phát
        if (isWorld && !isLoop && this.GetDistanceLevel(position, near, far) <= .01f) return null;

        int index = this.FindFreeVoice();
        if (index < 0) return null;

        Voice voice = this._Voices[index];
        voice.Id = id;
        voice.Ticket = ++this._NextTicket;
        voice.IsWorld = isWorld;
        voice.Follow = follow;
        voice.Position = position;
        voice.Near = near;
        voice.Far = far;
        voice.Volume = entry.Volume * volume;
        voice.Level = isLoop ? 0f : 1f;
        voice.LevelGoal = 1f;
        voice.LevelSpeed = 3f;
        voice.IsStopping = false;

        voice.Source.clip = entry.Clips[Random.Range(0, entry.Clips.Count)];
        voice.Source.loop = isLoop;
        voice.Source.pitch = pitch * Random.Range(entry.Pitch.x, entry.Pitch.y);
        voice.Source.time = isLoop ? Random.Range(0f, voice.Source.clip.length * .8f) : 0f;
        this.ApplyVoice(voice);
        voice.Source.Play();

        return isLoop ? new SoundLoop(this, index, voice.Ticket) : null;
    }

    protected virtual int FindFreeVoice()
    {
        for (int i = 0; i < this._Voices.Count; i++)
            if (!this._Voices[i].Source.isPlaying) return i;

        return -1;
    }

    private void UpdateVoices(float deltaTime)
    {
        foreach (Voice voice in this._Voices)
        {
            if (!voice.Source.isPlaying) continue;

            voice.Level = Mathf.MoveTowards(voice.Level, voice.LevelGoal, deltaTime * voice.LevelSpeed);

            if (voice.IsStopping && voice.Level <= 0f)
            {
                voice.Source.Stop();
                continue;
            }

            if (voice.Follow != null) voice.Position = voice.Follow.position;
            this.ApplyVoice(voice);
        }
    }

    private void ApplyVoice(Voice voice)
    {
        float volume = voice.Volume * voice.Level * GameSettings.SFXLevel;

        if (voice.IsWorld)
        {
            volume *= this.GetDistanceLevel(voice.Position, voice.Near, voice.Far) * this._PauseWorld;
            voice.Source.panStereo = Mathf.Clamp(
                (voice.Position.x - GetListener().x) / PAN_DISTANCE, -1f, 1f) * PAN_MAX;
        }
        else
        {
            if (voice.Source.loop) volume *= this._PauseWorld;
            voice.Source.panStereo = 0f;
        }

        voice.Source.volume = volume;
    }

    // Càng xa càng nhỏ: giảm nhanh lúc mới rời ra, chậm dần về cuối, giống tai nghe thật hơn đường thẳng
    protected virtual float GetDistanceLevel(Vector2 position, float near, float far)
    {
        float distance = Vector2.Distance(position, GetListener());
        if (distance <= near) return 1f;
        if (distance >= far) return 0f;

        float left = 1f - (distance - near) / Mathf.Max(.01f, far - near);
        return Mathf.Pow(left, 1.7f);
    }

    /// <summary>Tai nghe đặt ở player, không có player (màn mở đầu) thì đặt ở camera.</summary>
    public static Vector2 GetListener()
    {
        if (PlayerCtrl.Instance != null) return PlayerCtrl.Instance.transform.position;

        Camera view = Camera.main;
        return view != null ? (Vector2)view.transform.position : Vector2.zero;
    }

    protected virtual void LateUpdate()
    {
        if (Instance != this) return;

        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, .1f);
        bool isPaused = Time.timeScale == 0f;

        this._PauseWorld = Mathf.MoveTowards(this._PauseWorld, isPaused ? PAUSE_WORLD : 1f, deltaTime * 4f);
        this._PauseMusic = Mathf.MoveTowards(this._PauseMusic, isPaused ? PAUSE_MUSIC : 1f, deltaTime * 2f);

        this.UpdateMusic(deltaTime);
        this.UpdateVoices(deltaTime);
    }
}
