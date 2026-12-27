using UnityEngine;

public enum FishGroup
{
    Small = 0,  // cá nhỏ: mỗi lượt vài con, bán lấy ít xu
    Big = 1,    // cá to: phải giằng co, bán được nhiều
    Rare = 2    // cá hiếm: không bán, để dán vào sổ kỷ niệm
}

/// <summary>Một loài cá ở bến câu.</summary>
[CreateAssetMenu(fileName = "Fish", menuName = "SO/Life/Fish")]
public class FishSO : ScriptableObject
{
    public string Id;
    [Tooltip("Key tên cá")]
    public string NameKey;
    public Sprite Icon;
    public FishGroup Group;
    [Tooltip("Mỗi lượt được bao nhiêu con")]
    public Vector2Int Count = new Vector2Int(1, 5);
    [Tooltip("Số càng lớn càng hay gặp so với các loài cùng nhóm")]
    public float Weight = 1f;
    [Tooltip("Giờ trong làng mà loài này ra ăn, 0..24. Hai số bằng nhau là lúc nào cũng có")]
    public Vector2 Hours;
    [Tooltip("Cá to: khoẻ hơn 1 thì giãy lâu và kéo căng dây nhanh hơn")]
    public float Strength = 1f;
    [Tooltip("Kỷ niệm dán vào sổ khi câu được lần đầu")]
    public string MemoryId;

    public bool IsAwake(float hour)
    {
        if (Mathf.Approximately(this.Hours.x, this.Hours.y)) return true;
        return this.Hours.x < this.Hours.y ? hour >= this.Hours.x && hour < this.Hours.y : hour >= this.Hours.x || hour < this.Hours.y;
    }
}
