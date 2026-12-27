using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Tìm lý do game bị văng trên điện thoại. Lúc chơi thì ghi lại đang làm gì, lần mở sau hỏi Android vì sao lần trước game bị đóng.
/// Mọi thứ nằm trong nhat_ky_loi.txt ở thư mục riêng của game, không gửi đi đâu.
/// Đang bật chế độ thử quảng cáo (AdsConfig.IsTestMode) thì hiện luôn lên màn hình để chụp lại; bản bán thật thì chỉ ghi file.
/// </summary>
public class ExitReport : MonoBehaviour
{
    private const string LOG_FILE = "nhat_ky_loi.txt";
    private const string TRACE_FILE = "vet_loi.bin";
    private const string STATE_FILE = "dang_lam_gi.txt";
    private const string SEEN_KEY = "ExitReport_Seen";
    private const string CONFIG_PATH = "SO/Service/AdsConfig";
    private const float STATE_TIME = 5f;
    private const long MAX_LOG = 200000;

    private float _Timer;
    private int _ErrorCount;
    private string _Message;

    private static string GetPath(string file) => Path.Combine(Application.persistentDataPath, file);

#if UNITY_ANDROID && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject owner = new GameObject("Exit_Report");
        DontDestroyOnLoad(owner);
        owner.AddComponent<ExitReport>().ReadLastExit();
    }
#endif

    private void OnEnable() => Application.logMessageReceived += this.HandleLog;
    private void OnDisable() => Application.logMessageReceived -= this.HandleLog;

    // =========================================================
    // LÚC ĐANG CHƠI: GHI LẠI ĐANG LÀM GÌ
    // =========================================================

    private void Update()
    {
        this._Timer -= Time.unscaledDeltaTime;
        if (this._Timer > 0f) return;

        this._Timer = STATE_TIME;
        Write(STATE_FILE, GetState(), false);
    }

    public static string GetState()
    {
        QuestRun run = QuestManager.Instance != null ? QuestManager.Instance.Run : null;
        string job = run != null ? run.Quest.Id + " bước " + run.StepIndex + ", hỏng " + run.Fails + " lần" : "không có việc";
        string place = PlayerCtrl.Instance != null ? ((Vector2)PlayerCtrl.Instance.transform.position).ToString("F0") : "chưa vào làng";
        long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20;

        return DateTime.Now.ToString("HH:mm:ss") + " | " + job + " | " + place +
               " | chơi được " + Mathf.RoundToInt(Time.realtimeSinceStartup / 60f) + " phút | bộ nhớ " + memory + " MB | " +
               SystemInfo.graphicsDeviceType + (AdsManager.IsShowing ? " | đang hiện quảng cáo" : "");
    }

    private void HandleLog(string message, string stack, LogType type)
    {
        if (type != LogType.Exception || this._ErrorCount >= 20) return;

        this._ErrorCount++;
        Write(LOG_FILE, "[LỖI CODE] " + GetState() + "\n" + message + "\n" + stack + "\n", true);
    }

    private static void Write(string file, string text, bool isAppend)
    {
        try
        {
            string path = GetPath(file);
            if (!isAppend || File.Exists(path) && new FileInfo(path).Length > MAX_LOG) File.WriteAllText(path, text);
            else File.AppendAllText(path, text);
        }
        catch (Exception error)
        {
            // Đầy bộ nhớ hay mất quyền ghi thì thôi, không được làm hỏng cuộc chơi
            Debug.LogWarning("ExitReport: không ghi được. " + error.Message);
        }
    }

    // =========================================================
    // LẦN MỞ SAU: HỎI ANDROID (từ Android 11)
    // =========================================================

#if UNITY_ANDROID && !UNITY_EDITOR
    private void ReadLastExit()
    {
        try
        {
            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                if (version.GetStatic<int>("SDK_INT") < 30) return;

            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject manager = activity.Call<AndroidJavaObject>("getSystemService", "activity"))
            using (AndroidJavaObject exits = manager.Call<AndroidJavaObject>("getHistoricalProcessExitReasons", activity.Call<string>("getPackageName"), 0, 1))
            {
                if (exits.Call<int>("size") == 0) return;

                using (AndroidJavaObject exit = exits.Call<AndroidJavaObject>("get", 0))
                {
                    string time = exit.Call<long>("getTimestamp").ToString();
                    if (PlayerPrefs.GetString(SEEN_KEY) == time) return;

                    PlayerPrefs.SetString(SEEN_KEY, time);
                    PlayerPrefs.Save();

                    int reason = exit.Call<int>("getReason");
                    bool isPlaying = exit.Call<int>("getImportance") <= 125;       // lúc đó game đang ở trước mặt
                    if (!IsFault(reason, isPlaying)) return;

                    string last = File.Exists(GetPath(STATE_FILE)) ? File.ReadAllText(GetPath(STATE_FILE)) : "không rõ";
                    bool hasTrace = this.SaveTrace(exit);
                    this.Report(
                        "Lý do: " + GetReasonName(reason) + ", mã " + exit.Call<int>("getStatus") + "\n" +
                        "Android ghi: " + exit.Call<string>("getDescription") + "\n" +
                        "Bộ nhớ: " + exit.Call<long>("getRss") / 1024 + " MB\n" +
                        "Đang làm: " + last + "\n" +
                        "Máy: " + SystemInfo.deviceModel + ", " + SystemInfo.operatingSystem + ", " + SystemInfo.graphicsDeviceName +
                        ", RAM " + SystemInfo.systemMemorySize + " MB, bản " + Application.version + (hasTrace ? "\nCó vết lỗi: " + TRACE_FILE : ""));
                }
            }
        }
        catch (Exception error)
        {
            Debug.LogWarning("ExitReport: không hỏi được Android. " + error.Message);
        }
    }

    private bool SaveTrace(AndroidJavaObject exit)
    {
        using (AndroidJavaObject input = exit.Call<AndroidJavaObject>("getTraceInputStream"))
        {
            if (input == null) return false;

            using (AndroidJavaObject output = new AndroidJavaObject("java.io.FileOutputStream", GetPath(TRACE_FILE)))
            using (AndroidJavaClass files = new AndroidJavaClass("android.os.FileUtils"))
            {
                files.CallStatic<long>("copy", input, output);
                output.Call("close");
                input.Call("close");
            }

            return true;
        }
    }
#endif

    // Số theo ApplicationExitInfo của Android
    public static bool IsFault(int reason, bool isPlaying)
    {
        switch (reason)
        {
            case 4: case 5: case 6: case 7: case 9: return true;
            case 2: case 3: return isPlaying;       // đang nằm nền mà bị dọn thì là chuyện thường
            default: return false;
        }
    }

    public static string GetReasonName(int reason)
    {
        switch (reason)
        {
            case 2: return "bị hệ thống tắt";
            case 3: return "máy hết bộ nhớ";
            case 4: return "lỗi phần Java (quảng cáo, mua hàng)";
            case 5: return "lỗi phần lõi (đồ hoạ, Unity)";
            case 6: return "game đứng quá lâu";
            case 7: return "không khởi động được";
            case 9: return "dùng quá nhiều tài nguyên";
            default: return "khác (" + reason + ")";
        }
    }

    // =========================================================
    // BÁO CHO NGƯỜI LÀM GAME
    // =========================================================

    public void Report(string text)
    {
        Write(LOG_FILE, "[GAME BỊ ĐÓNG] " + DateTime.Now.ToString("dd/MM HH:mm") + "\n" + text + "\n\n", true);

        AdsConfigSO config = Resources.Load<AdsConfigSO>(CONFIG_PATH);
        if (config != null && config.IsTestMode) this._Message = text;
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(this._Message)) return;

        float unit = Screen.height / 100f;
        Rect box = new Rect(Screen.width * .14f, unit * 12f, Screen.width * .72f, unit * 76f);
        GUIStyle text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(unit * 3.4f), wordWrap = true, richText = false };
        GUIStyle button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(unit * 4f) };

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, .88f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = old;

        Rect inside = new Rect(box.x + unit * 3f, box.y + unit * 3f, box.width - unit * 6f, box.height - unit * 17f);
        GUI.Label(inside, "LẦN TRƯỚC GAME BỊ VĂNG. Chụp màn hình này lại nhé.\n\n" + this._Message, text);
        if (GUI.Button(new Rect(box.center.x - unit * 15f, box.yMax - unit * 12f, unit * 30f, unit * 9f), "Đóng", button)) this._Message = null;
    }
}
