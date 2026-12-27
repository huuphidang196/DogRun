using UnityEngine;

public enum ShopTab
{
    Book = 0,       // sổ kỷ niệm
    Eatery = 1,     // quán của mẹ
    Yard = 2,       // sân nhà Tí
    Outfit = 3,     // quần áo
    Slipper = 4,    // kiểu dép
    Fishing = 5,    // gói câu cá
    Festival = 6,   // đồ Tết, Trung thu
    Special = 7     // sổ mùa, tắt quảng cáo
}

/// <summary>
/// Một món ở cửa hàng của bác bán đồ chơi. Mua một lần, giữ mãi.
/// Có thể mua bằng xu, bằng tiền thật, hoặc cả hai cửa. Không bán xu bằng tiền thật.
/// </summary>
[CreateAssetMenu(fileName = "ShopItem", menuName = "SO/Life/Shop Item")]
public class ShopItemSO : ScriptableObject
{
    public string Id;
    public ShopTab Tab;
    public int Order;
    public Sprite Icon;
    public string TitleKey;
    public string NoteKey;

    [Header("Giá")]
    [Tooltip("Giá xu. 0 = không bán bằng xu")]
    public int CoinPrice;
    [Tooltip("Mã sản phẩm trên CH Play. Để trống = không bán bằng tiền thật")]
    public string ProductId;
    [Tooltip("Giá hiện ra khi chưa hỏi được CH Play (VND)")]
    public int VndPrice;

    [Header("Khi nào bán")]
    [Tooltip("Phải có món này trước (VD: quyển 3 cần quyển 2)")]
    public string RequireId;
    [Tooltip("Chỉ bán trong mùa: tet, trungthu. Để trống là bán quanh năm")]
    public string Season;

    [Header("Đồ bày trong làng")]
    [Tooltip("Mua món này thì được luôn các món có Id trong danh sách (gói quán, gói câu cá)")]
    public string[] Includes;
}
