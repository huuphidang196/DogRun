using UnityEngine;

[CreateAssetMenu(
    fileName = "ItemExchangeData",
    menuName = "SO/Market/Item Exchange Data"
)]
public class ItemExchangeDataSO : ScriptableObject
{
    [Header("Item")]
    [SerializeField] private ItemType _ItemType;
    [SerializeField] private Sprite _Icon;
    [SerializeField] private string _ItemName_Vie;
    [SerializeField] private string _ItemName_Eng;

    [Header("Price")]
    [SerializeField] private int _BuyPrice;
    [SerializeField] private int _SellPrice;

    [Header("Trade Settings")]
    [SerializeField] private bool _CanBuy = true;
    [SerializeField] private bool _CanSell = true;
    [Tooltip("Nhiều nhất được có bao nhiêu món. 0 = không giới hạn, 1 = mua một lần là đủ (cần câu siêu cấp)")]
    [SerializeField] private int _MaxOwn = 0;

    [Header("Tác dụng (Key trong LanguageConfigSO, để trống thì không hiện)")]
    [SerializeField] private string _NoteKey;

    public ItemType ItemType => _ItemType;
    public Sprite Icon => _Icon;
    public string ItemName_Vie => _ItemName_Vie;
    public string ItemName_Eng => _ItemName_Eng;

    public int BuyPrice => _BuyPrice;
    public int SellPrice => _SellPrice;

    public bool CanBuy => _CanBuy;
    public bool CanSell => _CanSell;
    public int MaxOwn => _MaxOwn;
    public string NoteKey => _NoteKey;
}
public enum ExchangeMode
{
    Buy,
    Sell
}