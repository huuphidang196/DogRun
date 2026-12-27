using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Nút lưu ảnh kỷ niệm: chụp đúng khung tranh trên màn hình (kể cả viền và tên) rồi lưu về máy.</summary>
public class UIPhotoButton : StandMonoBehaviour
{
    [SerializeField] protected Button _Button;
    [Tooltip("Khung cần chụp")]
    [SerializeField] protected RectTransform _Area;
    [Tooltip("Ẩn đi lúc chụp")]
    [SerializeField] protected List<GameObject> _Hides = new List<GameObject>();
    [SerializeField] protected string _FileName = "Cau_Vang";

    private bool _IsBusy;

    protected override void Start()
    {
        base.Start();
        this._Button.onClick.AddListener(() => { if (!this._IsBusy) this.StartCoroutine(this.ShotRoutine()); });
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._IsBusy = false;
    }

    protected virtual IEnumerator ShotRoutine()
    {
        this._IsBusy = true;
        List<GameObject> hidden = this._Hides.FindAll(x => x != null && x.activeSelf);
        foreach (GameObject target in hidden) target.SetActive(false);

        yield return new WaitForEndOfFrame();
        Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
        foreach (GameObject target in hidden) target.SetActive(true);

        RectInt rect = this.GetScreenRect(screen.width, screen.height);
        Texture2D picture = new Texture2D(rect.width, rect.height, TextureFormat.RGB24, false);
        picture.SetPixels(screen.GetPixels(rect.x, rect.y, rect.width, rect.height));
        picture.Apply();

        bool isInGallery = PhotoSaver.Save(picture, this._FileName + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Destroy(screen);
        Destroy(picture);

        AudioManager.Play(SoundId.POP);
        UIToast.ShowKey(isInGallery ? "photo.saved" : "photo.saved.app");
        this._IsBusy = false;
    }

    protected virtual RectInt GetScreenRect(int width, int height)
    {
        Canvas canvas = this._Area.GetComponentInParent<Canvas>().rootCanvas;
        Camera view = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3[] corners = new Vector3[4];
        this._Area.GetWorldCorners(corners);

        Vector2 min = RectTransformUtility.WorldToScreenPoint(view, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(view, corners[2]);
        int x = Mathf.Clamp(Mathf.RoundToInt(min.x), 0, width - 2);
        int y = Mathf.Clamp(Mathf.RoundToInt(min.y), 0, height - 2);
        return new RectInt(x, y, Mathf.Clamp(Mathf.RoundToInt(max.x) - x, 1, width - x), Mathf.Clamp(Mathf.RoundToInt(max.y) - y, 1, height - y));
    }
}
