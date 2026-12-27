using System.Collections.Generic;
using UnityEngine;

/// <summary>Vật thả xuống suối (thuyền giấy, cá chép): dập dềnh, lắc nhẹ, trôi theo dòng rồi mờ dần ở phía xa.</summary>
public class FloatingProp : MonoBehaviour
{
    [SerializeField] protected float _LifeTime = 18f;
    [SerializeField] protected float _FadeTime = 3f;

    private SpriteRenderer _Body;
    private Vector3 _Home;
    private Vector2 _Velocity;
    private float _Phase;
    private float _Time;
    private List<Sprite> _Frames;

    /// <param name="velocity">Dòng nước chảy hướng nào, bao nhiêu unit mỗi giây</param>
    /// <param name="frames">Các khung hình bơi, để trống thì một hình</param>
    public static FloatingProp Add(SpriteRenderer body, Vector2 velocity, List<Sprite> frames = null)
    {
        FloatingProp prop = body.transform.parent.gameObject.AddComponent<FloatingProp>();
        prop._Body = body;
        prop._Frames = frames;
        prop._Home = body.transform.localPosition;
        prop._Velocity = velocity * Random.Range(.85f, 1.15f);
        prop._Phase = Random.value * 6f;
        return prop;
    }

    protected virtual void Update()
    {
        this._Time += Time.deltaTime;
        this._Phase += Time.deltaTime * 2.1f;
        this.transform.position += (Vector3)(this._Velocity * (Mathf.Min(1f, this._Time * .8f) * Time.deltaTime));

        this._Body.transform.localPosition = this._Home + new Vector3(Mathf.Sin(this._Phase * .6f) * .12f, Mathf.Sin(this._Phase) * .05f, 0f);
        this._Body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(this._Phase * .7f) * 5f);

        // Quẫy đuôi: trái, giữa, phải, giữa
        if (this._Frames != null && this._Frames.Count > 1)
        {
            int count = this._Frames.Count * 2 - 2;
            int index = (int)(this._Phase * 3.2f) % count;
            this._Body.sprite = this._Frames[index < this._Frames.Count ? index : count - index];
        }

        Color color = this._Body.color;
        color.a = Mathf.Clamp01((this._LifeTime - this._Time) / this._FadeTime);
        this._Body.color = color;
        if (color.a <= 0f) this.gameObject.SetActive(false);
    }
}
