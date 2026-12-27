using UnityEngine;

/// <summary>Cánh hoa đào bay nhẹ trong khung hình suốt mấy ngày Tết. Ngoài mùa thì tắt hẳn.</summary>
public class SeasonParticles : StandMonoBehaviour
{
    [SerializeField] protected ParticleSystem _Particles;
    [Tooltip("Mùa hay ngày lễ: tet, trungthu, hoặc Id trong HolidaySO")]
    [SerializeField] protected string _Season = SeasonCalendar.TET;

    private float _Timer;

    protected virtual void LateUpdate()
    {
        this._Timer -= Time.unscaledDeltaTime;
        if (this._Timer <= 0f)
        {
            this._Timer = 1f;
            bool isShow = SeasonCalendar.IsNow(this._Season);
            if (isShow && !this._Particles.isPlaying) this._Particles.Play();
            else if (!isShow && this._Particles.isPlaying) this._Particles.Stop();
        }

        Camera view = Camera.main;
        if (this._Particles.isPlaying && view != null) this.transform.position = new Vector3(view.transform.position.x, view.transform.position.y, 0f);
    }
}
