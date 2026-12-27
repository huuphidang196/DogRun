using UnityEngine;

/// <summary>
/// Hình của một con vật hay một người chạy theo khung hình: đứng, đi hoặc chạy, và một động tác riêng.
/// Dùng cho những con không cần Animator: ngỗng, gà, trâu, vịt, chim sẻ, cô giáo...
/// </summary>
[CreateAssetMenu(fileName = "Actor", menuName = "SO/Life/Actor")]
public class ActorSO : ScriptableObject
{
    public string Id;

    [Header("Khung hình (vẽ quay mặt sang phải)")]
    public Sprite[] Idle;
    public float IdleRate = 2f;
    public Sprite[] Move;
    [Tooltip("Số khung mỗi giây khi chạy đúng MoveSpeed. Chạy nhanh hay chậm hơn thì khung cũng đổi theo")]
    public float MoveRate = 10f;
    public float MoveSpeed = 5f;
    public Sprite[] Special;
    public float SpecialRate = 6f;

    [Header("Cỡ")]
    [Tooltip("Cao bao nhiêu unit trong cảnh")]
    public float Height = 1.5f;
    public Vector2 Shadow = new Vector2(1.2f, .4f);

    [Tooltip("Animator có sẵn (dùng cho bảy con chó). Có Animator thì bỏ qua các khung hình ở trên")]
    public RuntimeAnimatorController Animator;
}
