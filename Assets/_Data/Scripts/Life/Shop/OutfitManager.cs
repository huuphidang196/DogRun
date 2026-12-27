using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quần áo của Tí: đổi màu áo, quần, nón trên đúng bộ hình đang có, nên mọi động tác đều mặc được.
/// Shader DogRun/Outfit nhận ra vùng áo đỏ, quần xanh, nón lá theo sắc màu rồi thay màu, da và tóc giữ nguyên.
/// </summary>
public class OutfitManager : Singleton<OutfitManager>
{
    [Serializable]
    public class Outfit
    {
        [Tooltip("Id trong cửa hàng")]
        public string Id;
        public Color Shirt = Color.white;
        public Color Shorts = Color.white;
        public Color Hat = Color.white;
        [Tooltip("Hoa văn chấm nhỏ trên áo, 0 là trơn")]
        [Range(0f, 1f)] public float Dots;
        public Color DotColor = Color.yellow;
    }

    private static readonly int SHIRT = Shader.PropertyToID("_ShirtColor");
    private static readonly int SHORTS = Shader.PropertyToID("_ShortsColor");
    private static readonly int HAT = Shader.PropertyToID("_HatColor");
    private static readonly int DOTS = Shader.PropertyToID("_Dots");
    private static readonly int DOT_COLOR = Shader.PropertyToID("_DotColor");

    [SerializeField] protected Shader _Shader;
    [SerializeField] protected SpriteRenderer _Player;
    [SerializeField] protected List<Outfit> _Outfits = new List<Outfit>();

    private readonly Dictionary<string, Material> _Materials = new Dictionary<string, Material>();
    private Material _Default;
    private string _Worn;

    protected override void Awake()
    {
        base.Awake();
        this._Default = this._Player.sharedMaterial;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Life.OnChanged += this.Apply;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Life.OnChanged -= this.Apply;
    }

    protected override void Start()
    {
        base.Start();
        this.Apply();
    }

    protected virtual void Apply()
    {
        string id = Life.Data.Outfit;
        if (id == this._Worn) return;

        this._Worn = id;
        this._Player.sharedMaterial = this.GetMaterial(id) ?? this._Default;
    }

    protected virtual Material GetMaterial(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (this._Materials.TryGetValue(id, out Material found)) return found;

        Outfit outfit = this._Outfits.Find(x => x.Id == id);
        if (outfit == null || this._Shader == null) return null;

        Material material = new Material(this._Shader) { name = "Ao_" + id };
        material.SetColor(SHIRT, outfit.Shirt);
        material.SetColor(SHORTS, outfit.Shorts);
        material.SetColor(HAT, outfit.Hat);
        material.SetFloat(DOTS, outfit.Dots);
        material.SetColor(DOT_COLOR, outfit.DotColor);
        this._Materials[id] = material;
        return material;
    }

    /// <summary>Vật liệu để hình trong cửa hàng hiện đúng màu áo. Món khác thì trả về null.</summary>
    public static Material GetPreview(string id) => Instance != null ? Instance.GetMaterial(id) : null;

    protected virtual void OnDestroy()
    {
        foreach (Material material in this._Materials.Values) if (material != null) Destroy(material);
    }
}
