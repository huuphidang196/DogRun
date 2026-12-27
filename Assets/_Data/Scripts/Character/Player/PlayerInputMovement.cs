using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInputMovement : ObjInputMovement
{
    [SerializeField] protected float _Speed = 5f;

    /// <summary>Nhân thêm vào tốc độ, 1 = bình thường. Đang ôm đồ thì PlayerCarry giảm số này xuống.</summary>
    public float SpeedFactor { get; set; } = 1f;

    public override Vector2 OutputMovement()
    {
        this._Output_Velocity = GameDataManager.Instance.IsPlayerThrow() ? Vector2.zero : GameDataManager.Instance.Player_Direction;
        return this._Output_Velocity * this._Speed * this.SpeedFactor * PlayerBuff.Factor;
    }
}
