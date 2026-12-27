using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kho hình và nhân vật dùng lúc chạy (việc sinh tự động, chuyện bất chợt, con vật rượt đuổi...).
/// Gọi theo tên: LifeArt.Sprite("ic_thu"), LifeArt.Actor("ngong"). Menu 28 tự điền kho này.
/// </summary>
[CreateAssetMenu(fileName = "LifeArt", menuName = "SO/Life/Life Art")]
public class LifeArtSO : ScriptableObject
{
    [Header("Dùng chung")]
    public Material Material;
    public Sprite Shadow;
    public Sprite Glow;
    public Sprite Ring;
    public Sprite Arrow;

    [Header("Hình rời và nhân vật")]
    public List<Sprite> Sprites = new List<Sprite>();
    public List<ActorSO> Actors = new List<ActorSO>();

    private Dictionary<string, Sprite> _Sprites;
    private Dictionary<string, ActorSO> _Actors;

    public Sprite FindSprite(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (this._Sprites == null || this._Sprites.Count == 0)
        {
            this._Sprites = new Dictionary<string, Sprite>();
            foreach (Sprite sprite in this.Sprites) if (sprite != null) this._Sprites[sprite.name] = sprite;
        }

        return this._Sprites.TryGetValue(id, out Sprite found) ? found : null;
    }

    public ActorSO FindActor(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (this._Actors == null || this._Actors.Count == 0)
        {
            this._Actors = new Dictionary<string, ActorSO>();
            foreach (ActorSO actor in this.Actors) if (actor != null) this._Actors[actor.Id] = actor;
        }

        return this._Actors.TryGetValue(id, out ActorSO found) ? found : null;
    }

    private void OnValidate()
    {
        this._Sprites = null;
        this._Actors = null;
    }
}

public static class LifeArt
{
    private const string PATH = "SO/Life/LifeArt";
    private static LifeArtSO _Art;

    public static LifeArtSO Asset => _Art != null ? _Art : _Art = Resources.Load<LifeArtSO>(PATH);

    public static Sprite Sprite(string id)
    {
        Sprite sprite = Asset != null ? Asset.FindSprite(id) : null;
        if (sprite == null && !string.IsNullOrEmpty(id)) Debug.LogWarning("LifeArt: không có hình " + id);
        return sprite;
    }

    public static ActorSO Actor(string id)
    {
        ActorSO actor = Asset != null ? Asset.FindActor(id) : null;
        if (actor == null && !string.IsNullOrEmpty(id)) Debug.LogWarning("LifeArt: không có nhân vật " + id);
        return actor;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _Art = null;
}
