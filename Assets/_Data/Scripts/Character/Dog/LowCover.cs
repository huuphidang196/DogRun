using UnityEngine;

/// <summary>
/// Đánh dấu vật thấp hoặc mảnh: hàng rào, gốc cây, cột điện, ghế, chum.
/// Đặt lên từng vật hay lên cả nhóm cha đều được.
/// - Chó đang thảnh thơi trong sân: vẫn bị che như thường, để player còn chỗ nấp mà lẻn vào.
/// - Chó đang đuổi, đang tìm, đang trên đường về: nhìn qua được. Player đứng sau hàng rào thấp thì vẫn thấy.
/// Vật chặn đường thì vẫn chặn: chó phải chạy vòng qua, không vồ xuyên rào.
/// </summary>
public class LowCover : MonoBehaviour
{
}
