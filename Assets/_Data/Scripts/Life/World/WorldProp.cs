using UnityEngine;

/// <summary>
/// Đặt một hình vào làng lúc đang chạy, xếp trước sau đúng như người, cây và nhà:
/// trục sắp xếp là y + z nên nâng z lên chừng FOOT thì vật được tính theo chân của nó.
/// </summary>
public static class WorldProp
{
    public const string UPRIGHT_LAYER = "Layer 3";
    public const string GROUND_LAYER = "Default";
    public const int UPRIGHT_ORDER = 2;
    public const float FOOT = .95f;

    /// <summary>Tâm Tí cao hơn bàn chân chừng này. Toạ độ nhiệm vụ đều tính theo tâm Tí.</summary>
    public const float PLAYER_FEET = .9f;

    /// <summary>Một object rỗng đứng ở chân (foot), con của nó tự xếp đúng thứ tự trước sau.</summary>
    public static GameObject Root(string name, Vector2 foot, Transform parent = null)
    {
        GameObject root = new GameObject(name);
        if (parent != null) root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(foot.x, foot.y, FOOT);
        return root;
    }

    /// <summary>Hình đứng: chân hình nằm đúng ở foot, cao height unit, có bóng dưới chân.</summary>
    public static SpriteRenderer Upright(string name, Sprite sprite, Vector2 foot, float height, bool hasShadow = true, Transform parent = null)
    {
        GameObject root = Root(name, foot, parent);
        SpriteRenderer renderer = AddSprite(root.transform, "Hinh", sprite, UPRIGHT_LAYER, UPRIGHT_ORDER);
        FitHeight(renderer, height);

        if (hasShadow && sprite != null)
            AddShadow(root.transform, new Vector2(sprite.bounds.size.x * renderer.transform.localScale.x * .8f, .32f));

        return renderer;
    }

    /// <summary>Hình nằm bẹt trên mặt đất: dấu chân, vòng phấn, vệt sáng.</summary>
    public static SpriteRenderer Flat(string name, Sprite sprite, Vector2 center, float width, int order = 40, Transform parent = null)
    {
        GameObject root = new GameObject(name);
        if (parent != null) root.transform.SetParent(parent, false);
        root.transform.position = center;

        SpriteRenderer renderer = AddSprite(root.transform, "Hinh", sprite, GROUND_LAYER, order);
        if (sprite != null) renderer.transform.localScale = Vector3.one * (width / Mathf.Max(.01f, sprite.bounds.size.x));
        return renderer;
    }

    public static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, string layer, int order)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);

        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        if (LifeArt.Asset != null && LifeArt.Asset.Material != null) renderer.sharedMaterial = LifeArt.Asset.Material;
        return renderer;
    }

    /// <summary>Phóng hình cho cao đúng height và hạ xuống cho mép dưới chạm chân, dù điểm neo của hình ở đâu.</summary>
    public static void FitHeight(SpriteRenderer renderer, float height)
    {
        if (renderer.sprite == null) return;

        Bounds bounds = renderer.sprite.bounds;
        float scale = height / Mathf.Max(.01f, bounds.size.y);
        renderer.transform.localScale = Vector3.one * scale;
        renderer.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
    }

    public static SpriteRenderer AddShadow(Transform parent, Vector2 size)
    {
        LifeArtSO art = LifeArt.Asset;
        if (art == null || art.Shadow == null) return null;

        SpriteRenderer shadow = AddSprite(parent, "Bong_Chan", art.Shadow, UPRIGHT_LAYER, UPRIGHT_ORDER - 1);
        Vector2 real = art.Shadow.bounds.size;
        shadow.transform.localPosition = new Vector3(0f, .04f, 0f);
        shadow.transform.localScale = new Vector3(size.x / real.x, size.y / real.y, 1f);
        shadow.color = new Color(1f, 1f, 1f, .42f);
        return shadow;
    }

    /// <summary>Mặt đất dưới chân Tí ngay lúc này.</summary>
    public static Vector2 PlayerFoot =>
        PlayerCtrl.Instance != null
            ? (Vector2)PlayerCtrl.Instance.transform.position + Vector2.down * PLAYER_FEET
            : Vector2.zero;

    public static Vector2 PlayerPosition =>
        PlayerCtrl.Instance != null ? (Vector2)PlayerCtrl.Instance.transform.position : Vector2.zero;
}
