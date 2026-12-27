using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Nút lún xuống khi nhấn và nảy lại khi thả. Nút đang bị khoá (interactable = false) thì đứng yên.
/// </summary>
public class UIPressEffect : StandMonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] protected Transform _Target;
    [SerializeField] protected Selectable _Selectable;
    [SerializeField] protected float _PressedScale = .9f;
    [SerializeField] protected float _Speed = 18f;

    private bool _IsPressed;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Target == null) this._Target = this.transform;
        if (this._Selectable == null) this._Selectable = GetComponent<Selectable>();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        this._IsPressed = false;
        if (this._Target != null) this._Target.localScale = Vector3.one;
    }

    public virtual void OnPointerDown(PointerEventData eventData)
    {
        this._IsPressed = this._Selectable == null || this._Selectable.IsInteractable();
        if (this._IsPressed) AudioManager.Play(SoundId.UI_CLICK);
    }

    public virtual void OnPointerUp(PointerEventData eventData) => this._IsPressed = false;

    protected virtual void Update()
    {
        if (this._Target == null) return;

        float goal = this._IsPressed ? this._PressedScale : 1f;
        float scale = this._Target.localScale.x;

        if (Mathf.Abs(scale - goal) < .001f) return;

        scale = Mathf.Lerp(scale, goal, 1f - Mathf.Exp(-this._Speed * Time.unscaledDeltaTime));
        this._Target.localScale = Vector3.one * (Mathf.Abs(scale - goal) < .004f ? goal : scale);
    }
}
