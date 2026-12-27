using UnityEngine;

/// <summary>Mưa rơi trong khung hình: hạt mưa chéo và gợn nước dưới đất. Màn hình chỉ xanh hơn một chút, không tối.</summary>
public class RainView : StandMonoBehaviour
{
    [SerializeField] protected ParticleSystem _Drops;
    [SerializeField] protected ParticleSystem _Ripples;
    [SerializeField] protected SpriteRenderer _Tint;
    [SerializeField, Range(0f, 1f)] protected float _TintAlpha = .16f;

    private float _Left;
    private float _Level;
    private AudioManager.SoundLoop _Sound;

    public bool IsRaining => this._Left > 0f;

    public virtual void Play(float time)
    {
        this._Left = time;
        this._Drops.Play();
        this._Ripples.Play();
        if (this._Sound == null || !this._Sound.IsAlive) this._Sound = AudioManager.LoopFlat(SoundId.RAIN);
    }

    /// <summary>Tạnh mưa sớm.</summary>
    public virtual void Stop() => this._Left = Mathf.Min(this._Left, .01f);

    protected virtual void LateUpdate()
    {
        if (this._Left > 0f)
        {
            this._Left -= Time.deltaTime;
            if (this._Left <= 0f)
            {
                this._Drops.Stop();
                this._Ripples.Stop();
                this._Sound?.Stop(2f);
                this._Sound = null;
            }
        }

        this._Level = Mathf.MoveTowards(this._Level, this._Left > 0f ? 1f : 0f, Time.deltaTime * .8f);
        Color color = this._Tint.color;
        color.a = this._TintAlpha * this._Level;
        this._Tint.color = color;
        this._Tint.enabled = this._Level > 0f;

        Camera view = Camera.main;
        if (this._Level > 0f && view != null) this.transform.position = new Vector3(view.transform.position.x, view.transform.position.y, 0f);
    }
}
