using UnityEngine;

/// <summary>
/// Một ngày lễ trong năm. Ngày tính theo lịch thật ngoài đời, âm hay dương đều được.
/// Thêm ngày lễ mới: tạo SO trong Resources/SO/Life/Holiday, rồi điền Id đó vào ô Season của việc (QuestSO) là việc tự lên bảng tin đúng ngày.
/// </summary>
[CreateAssetMenu(fileName = "Holiday", menuName = "SO/Life/Holiday")]
public class HolidaySO : ScriptableObject
{
    public string Id;
    [Tooltip("Tên ngày lễ trên cuốn lịch")]
    public string NameKey;
    [Tooltip("Câu báo khi vào game đúng ngày đó")]
    public string NoteKey;
    public Sprite Icon;

    [Header("Ngày")]
    [Tooltip("Bật: Day và Month là ngày âm lịch")]
    public bool IsLunar;
    [Range(1, 31)] public int Day = 1;
    [Range(1, 12)] public int Month = 1;

    [Tooltip("Bắt đầu trước ngày đó mấy hôm. Số âm là bắt đầu sau. Ví dụ hội làng mùng 4: ngày 1/1 âm, Before = -3")]
    public int Before;
    [Tooltip("Kéo dài tới sau ngày đó mấy hôm. Số âm là hết trước. Ví dụ giao thừa: ngày 1/1 âm, Before = 1, After = -1")]
    public int After;

    [Header("Cuốn lịch")]
    [Tooltip("Hiện trong danh sách ngày vui của cuốn lịch")]
    public bool IsListed = true;
}
