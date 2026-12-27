using UnityEngine;

/// <summary>Đàn ong: chừng chục con bay vòng quanh một điểm, mỗi con một nhịp.</summary>
public class BeeSwarm : MonoBehaviour
{
    private const int COUNT = 11;
    private const float SIZE = .42f;

    private readonly SpriteRenderer[] _Bees = new SpriteRenderer[COUNT];
    private readonly Vector4[] _Seeds = new Vector4[COUNT];
    private Sprite _Up;
    private Sprite _Down;
    private AudioManager.SoundLoop _Loop;

    protected virtual void Start()
    {
        this._Up = LifeArt.Sprite("ic_ong_len");
        this._Down = LifeArt.Sprite("ic_ong_xuong");

        for (int i = 0; i < COUNT; i++)
        {
            this._Bees[i] = WorldProp.AddSprite(this.transform, "Ong", this._Up, WorldProp.UPRIGHT_LAYER, WorldProp.UPRIGHT_ORDER + 1);
            this._Seeds[i] = new Vector4(Random.Range(2.2f, 4.2f), Random.Range(2.6f, 5f), Random.value * 6f, Random.Range(.5f, 1.15f));
        }

        WorldProp.AddShadow(this.transform, new Vector2(1.7f, .5f));
        this._Loop = AudioManager.Loop(SoundId.BEE, this.transform, this.transform.position, 4f, 18f);
    }

    protected virtual void LateUpdate()
    {
        for (int i = 0; i < COUNT; i++)
        {
            Vector4 seed = this._Seeds[i];
            float time = Time.time + seed.z;
            Vector3 position = new Vector3(Mathf.Sin(time * seed.x) * seed.w, 1.25f + Mathf.Sin(time * seed.y) * .55f * seed.w, 0f);
            bool isRight = Mathf.Cos(time * seed.x) > 0f;

            SpriteRenderer bee = this._Bees[i];
            bee.sprite = (int)(time * 18f) % 2 == 0 ? this._Up : this._Down;
            if (bee.sprite == null) continue;

            float scale = SIZE / Mathf.Max(.01f, bee.sprite.bounds.size.x);
            bee.transform.localPosition = position;
            bee.transform.localScale = new Vector3(isRight ? scale : -scale, scale, 1f);
        }
    }

    protected virtual void OnDestroy() => this._Loop?.Stop();
}
