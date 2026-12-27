using UnityEngine;

/// <summary>
/// Một kỷ niệm dán vào sổ: hình, tên và một hai câu kể. Bóng mờ trong sổ cho biết còn thiếu món nào.
/// </summary>
[CreateAssetMenu(fileName = "Memory", menuName = "SO/Life/Memory")]
public class MemorySO : ScriptableObject
{
    public string Id;
    [Tooltip("Thứ tự trong danh sách")]
    public int Order;
    public Sprite Icon;
    public string TitleKey;
    public string TextKey;
    [Tooltip("Gợi ý khi chưa có: tìm ở đâu")]
    public string HintKey;
}
