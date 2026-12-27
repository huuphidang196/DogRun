using UnityEngine;

/// <summary>Món đồ một nhân vật đang cầm trên tay (đèn ông sao): theo hướng quay mặt, nhún theo bước chân, trời tối thì toả sáng nhẹ.</summary>
public class HeldItem : MonoBehaviour
{
    private const float SORT_GAP = .02f;
    public const float LAMP_SIZE = 4.4f;
    public static readonly Color LampColor = new Color(1f, .62f, .22f);

    [SerializeField] protected Vector2 _Offset = new Vector2(.56f, .8f);

    private ActorView _View;
    private Transform _Body;
    private Transform _Lamp;

    public static HeldItem Add(ActorView view, Sprite sprite, float height, bool isLamp = true)
    {
        SpriteRenderer renderer = WorldProp.AddSprite(view.transform, "Do_Cam", sprite, WorldProp.UPRIGHT_LAYER, WorldProp.UPRIGHT_ORDER);
        if (sprite != null) renderer.transform.localScale = Vector3.one * (height / Mathf.Max(.01f, sprite.bounds.size.y));

        HeldItem item = renderer.gameObject.AddComponent<HeldItem>();
        item._View = view;
        item._Body = view.Renderer.transform;

        if (isLamp && DayLight.Instance != null) item._Lamp = DayLight.Instance.AddLamp(view.transform, LAMP_SIZE, LampColor);
        return item;
    }

    protected virtual void LateUpdate()
    {
        if (this._View == null) return;

        float bounce = this._View.Speed > .35f ? Mathf.Abs(Mathf.Sin(Time.time * 10f)) * .07f : 0f;
        this.transform.localPosition = new Vector3(this._Offset.x * this._View.FaceDir, this._Offset.y + bounce, 0f);

        // Thứ tự che khuất tính theo y + z: đứng ngay trước người cầm
        Vector3 position = this.transform.position;
        position.z = this._Body.position.y + this._Body.position.z - SORT_GAP - position.y;
        this.transform.position = position;

        if (this._Lamp != null) this._Lamp.localPosition = new Vector3(this.transform.localPosition.x, this.transform.localPosition.y, 0f);
    }
}
