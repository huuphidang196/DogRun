using UnityEngine;

/// <summary>Một món mẹ nấu, từ thứ Tí trồng và câu được.</summary>
[CreateAssetMenu(fileName = "Dish", menuName = "SO/Life/Dish")]
public class DishSO : ScriptableObject
{
    public string Id;
    public int Order;
    public string NameKey;
    public Sprite Icon;
    [Tooltip("Đem món này cho mẹ thì nấu được một phần")]
    public ItemType Ingredient;
    public int IngredientCount = 1;
    [Tooltip("Khách trả bao nhiêu cho một phần lúc bưng bê")]
    public int Price = 22;
    [Tooltip("Phải có món nâng cấp này mới nấu được. Để trống là có từ đầu")]
    public string RequireId;
}
