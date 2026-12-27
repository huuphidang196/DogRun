using System.Collections;
using UnityEngine;

/// <summary>Vài đốm bụi và sao toé ra một nhịp: bắt được con gà, dép trúng đích, đặt đồ xuống.</summary>
public class PuffFx : MonoBehaviour
{
    private const int COUNT = 7;
    private const float TIME = .45f;

    public static void Play(Vector2 position, string sprite = "ui_sao", float size = .42f)
    {
        Sprite picture = LifeArt.Sprite(sprite);
        if (picture == null) return;

        GameObject root = new GameObject("Hieu_Ung");
        root.transform.position = new Vector3(position.x, position.y, -6f);
        root.AddComponent<PuffFx>().StartCoroutine(root.GetComponent<PuffFx>().Run(picture, size));
    }

    protected virtual IEnumerator Run(Sprite picture, float size)
    {
        Transform[] parts = new Transform[COUNT];
        Vector2[] moves = new Vector2[COUNT];
        float scale = size / Mathf.Max(.01f, picture.bounds.size.y);

        for (int i = 0; i < COUNT; i++)
        {
            parts[i] = WorldProp.AddSprite(this.transform, "Sao", picture, WorldProp.UPRIGHT_LAYER, 64).transform;
            float angle = (i + Random.Range(-.2f, .2f)) * Mathf.PI * 2f / COUNT;
            moves[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + .35f) * Random.Range(1f, 1.7f);
        }

        for (float time = 0f; time < TIME; time += Time.deltaTime)
        {
            float progress = time / TIME;
            float out1 = 1f - (1f - progress) * (1f - progress);

            for (int i = 0; i < COUNT; i++)
            {
                parts[i].localPosition = moves[i] * out1;
                parts[i].localScale = Vector3.one * scale * Mathf.Sin(Mathf.Clamp01(1.15f - progress) * Mathf.PI * .5f);
                parts[i].localRotation = Quaternion.Euler(0f, 0f, progress * 160f * (i % 2 == 0 ? 1f : -1f));
            }

            yield return null;
        }

        Destroy(this.gameObject);
    }
}

/// <summary>Món đồ trên cao rơi xuống trước mặt Tí rồi biến mất.</summary>
public class FallingItem : MonoBehaviour
{
    public static void Drop(GameObject item, Vector2 toward)
    {
        ThrowTarget target = item.GetComponent<ThrowTarget>();
        if (target != null) Destroy(target);

        item.AddComponent<FallingItem>().StartCoroutine(item.GetComponent<FallingItem>().Run(toward));
    }

    protected virtual IEnumerator Run(Vector2 toward)
    {
        Vector3 from = this.transform.position;
        Vector3 to = new Vector3(Mathf.Lerp(from.x, toward.x, .55f), Mathf.Lerp(from.y, toward.y, .8f), from.z);

        for (float time = 0f; time < .6f; time += Time.deltaTime)
        {
            float progress = time / .6f;
            this.transform.position = Vector3.Lerp(from, to, progress) + Vector3.up * Mathf.Sin(progress * Mathf.PI) * 1.2f;
            this.transform.Rotate(0f, 0f, 420f * Time.deltaTime);
            yield return null;
        }

        yield return new WaitForSeconds(.5f);
        Destroy(this.gameObject);
    }
}
