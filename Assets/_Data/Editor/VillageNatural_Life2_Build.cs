// Đời sống trong làng, phần dựng bản Android: ghi mã AdMob, kiểm tra quảng cáo và mua hàng ngay trước khi dựng.
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static partial class VillageNatural
{
    private const string LF_GMA = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
    private const string LF_ADS = "Assets/_Data/Resources/SO/Service/AdsConfig.asset";
    private const string LF_IAP = "Assets/_Data/Resources/SO/Service/IapConfig.asset";

    [MenuItem("Tools/Village Natural/40. Quang cao: ghi ma ung dung AdMob vao cai dat")]
    public static void LfAdMobAppId()
    {
        var ads = AssetDatabase.LoadAssetAtPath<AdsConfigSO>(LF_ADS); if (ads == null) { Debug.LogError("Chua co AdsConfig, chay menu 28 truoc."); return; }
        var o = AssetDatabase.LoadAssetAtPath<ScriptableObject>(LF_GMA);
        if (o == null)
        {
            var t = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor"); if (t == null) { Debug.LogError("Khong thay goi AdMob."); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(LF_GMA)); o = ScriptableObject.CreateInstance(t); AssetDatabase.CreateAsset(o, LF_GMA);
        }
        var so = new SerializedObject(o); so.FindProperty("adMobAndroidAppId").stringValue = ads.AppId; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); AssetDatabase.SaveAssetIfDirty(o);
        Debug.Log("[Life] Ma ung dung AdMob: " + ads.AppId + (ads.IsTestMode ? " (ma thu cua Google)" : ""));
    }

    [MenuItem("Tools/Village Natural/41. Android: bat cai dat can cho quang cao va mua hang")]
    public static void LfAndroidSettings()
    {
        // Ba file mẫu Gradle nằm ở Assets/Plugins/Android, bật để Unity dùng tới
        var so = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
        foreach (var n in new[] { "useCustomBaseGradleTemplate", "useCustomMainGradleTemplate", "useCustomGradlePropertiesTemplate" }) { var p = so.FindProperty(n); if (p == null) Debug.LogWarning("Khong thay o " + n); else p.boolValue = true; }
        so.ApplyModifiedPropertiesWithoutUndo();

        // AdMob cần Android 7 (API 24) trở lên
        if ((int)PlayerSettings.Android.minSdkVersion < 24) PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
        LfAdMobAppId(); AssetDatabase.SaveAssets();
        Debug.Log("[Life] Android: toi thieu API " + (int)PlayerSettings.Android.minSdkVersion + ", dich API " + (int)PlayerSettings.Android.targetSdkVersion + " (0 = ban cao nhat da cai).");
    }

    /// <summary>Lỗi khiến bản dựng ra không dùng được. Trả về null nếu ổn.</summary>
    public static string LfServiceProblem()
    {
        var ads = AssetDatabase.LoadAssetAtPath<AdsConfigSO>(LF_ADS); var iap = AssetDatabase.LoadAssetAtPath<IapConfigSO>(LF_IAP); if (ads == null || iap == null) return null;

        if (ads.IsEnabled && !ads.IsTestMode)
        {
            if (!ads.PrivacyUrl.Trim().StartsWith("https://")) return "Có quảng cáo thật thì phải có trang chính sách quyền riêng tư. Dán đường dẫn (bắt đầu bằng https://) vào ô PrivacyUrl trong Resources/SO/Service/AdsConfig.";
            if (!ads.RealAppId.Contains("~")) return "Đã tắt chế độ thử quảng cáo nhưng ô RealAppId chưa có mã ứng dụng (mã có dấu ~). Mở Resources/SO/Service/AdsConfig.";
            if (!ads.RealRewardedId.Contains("/")) return "Đã tắt chế độ thử quảng cáo nhưng ô RealRewardedId chưa có mã (mã có dấu /). Mở Resources/SO/Service/AdsConfig.";
            if (!ads.RealInterstitialId.Contains("/")) return "Đã tắt chế độ thử quảng cáo nhưng ô RealInterstitialId chưa có mã (mã có dấu /). Mở Resources/SO/Service/AdsConfig.";
        }

        if (!iap.IsTestMode && !iap.IsKeyFormatRight) return "Khoá CH Play trong ô GooglePlayKey không đúng dạng, có thể chép thiếu. Mở Resources/SO/Service/IapConfig.";

        return null;
    }
}

/// <summary>
/// Chạy trước mỗi lần dựng: ghi mã AdMob, đánh dấu bản đưa lên CH Play (AAB).
/// Bản AAB còn bật mua thử thì nút mua chỉ hiện "Sắp mở bán", không phát đồ miễn phí.
/// </summary>
public class LifeBuildCheck : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    // Trước bộ chuẩn bị của Google (-1) để mã ứng dụng đã có sẵn
    public int callbackOrder => -50;

    public void OnPreprocessBuild(BuildReport report)
    {
        string problem = VillageNatural.LfServiceProblem();
        if (problem != null) throw new BuildFailedException(problem);

        // CH Play đòi mỗi kiến trúc 32-bit phải có bản 64-bit đi kèm. Điện thoại thật đều dùng ARM nên bỏ x86 là gọn nhất
        var arch = PlayerSettings.Android.targetArchitectures;
        if (report.summary.platform == BuildTarget.Android && (arch & AndroidArchitecture.X86) != 0 && (arch & AndroidArchitecture.X86_64) == 0)
            Debug.LogWarning("[Life] Đang bật x86 mà thiếu x86-64: CH Play sẽ không nhận bản này. Vào Player Settings > Other Settings > Target Architectures, bỏ tích x86.");

        VillageNatural.LfAdMobAppId();
        Mark(report.summary.platform == BuildTarget.Android && EditorUserBuildSettings.buildAppBundle);
    }

    public void OnPostprocessBuild(BuildReport report) => Mark(false);

    private static void Mark(bool isStoreBuild)
    {
        var iap = Resources.Load<IapConfigSO>("SO/Service/IapConfig");
        var ads = Resources.Load<AdsConfigSO>("SO/Service/AdsConfig");
        if (iap == null) return;

        if (isStoreBuild && iap.IsTestMode) Debug.LogWarning("[Life] Bản AAB này còn bật mua thử: nút mua bằng tiền thật chỉ hiện Sắp mở bán.");
        if (isStoreBuild && ads != null && ads.IsTestMode) Debug.LogWarning("[Life] Bản AAB này còn dùng quảng cáo thử của Google.");

        if (iap.IsStoreBuild == isStoreBuild) return;
        iap.IsStoreBuild = isStoreBuild;
        EditorUtility.SetDirty(iap);
        AssetDatabase.SaveAssetIfDirty(iap);
    }
}

#if UNITY_ANDROID
/// <summary>Tên dưới biểu tượng trên điện thoại: máy để tiếng Việt thì "Chạy đi, Cậu Vàng kìa!", máy tiếng khác thì Dog Run.</summary>
public class LifeAppName : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 10;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "launcher", "src", "main", "res", "values-vi");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "strings.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n    <string name=\"app_name\">Chạy đi, Cậu Vàng kìa!</string>\n</resources>\n");
    }
}
#endif
#endif
