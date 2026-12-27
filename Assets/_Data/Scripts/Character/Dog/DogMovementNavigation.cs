using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System;

public class DogMovementNavigation : ObjMovement
{
    public DogObjCtrl DogObjCtrl => this._ObjCtrl as DogObjCtrl;

    protected override void FixedUpdate()
    {
        if (this.DogObjCtrl.AIPath == null ||
            this.DogObjCtrl.DogInputData == null)
            return;

        this.SetupSmoothMovement();

        this.DogObjCtrl.AIPath.maxSpeed =
            this.GetSmoothSpeed(this.DogObjCtrl.DogInputMovement.OutputMovement().x);

        this.DogObjCtrl.AIPath.destination =
            this.DogObjCtrl.DogInputData.MoveTargetPosition;

        this.KeepApart();
    }

    private float _Speed;
    private bool _IsInPack;
    private bool _IsSmooth;

    // Bản mới (SO có Acceleration): chạy mượt và hãm được. Làm một lần, SO bản cũ thì không đụng tới gì
    protected virtual void SetupSmoothMovement()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        if (this._IsSmooth || config == null || config.Acceleration <= 0f) return;

        this._IsSmooth = true;

        if (this.DogObjCtrl.GetComponent<DogSmoothView>() == null)
            this.DogObjCtrl.gameObject.AddComponent<DogSmoothView>();

        // AIPath vốn lấy gia tốc theo tốc độ tối đa đang đặt: vừa hạ tốc độ là hết sức hãm, chó cứ thế ủi vào player
        this.DogObjCtrl.AIPath.maxAcceleration = Mathf.Max(config.Acceleration, config.Deceleration);

        // Đích di chuyển liên tục: để tới 2 giây mới tính lại đường thì chó chạy hết đường cũ rồi đứng khựng chờ đường mới
        this.DogObjCtrl.AIPath.autoRepath.maximumInterval = MAX_REPATH_TIME;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Speed = 0f;
        this._IsInPack = false;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        DogPack.Exit(this.DogObjCtrl);
    }

    private const float SKID_SCALE = 2.5f;

    /// <summary>Sức phanh gấp lúc gầm. 0 = SO bản cũ, dừng là dừng ngay.</summary>
    public float SkidDeceleration =>
        this.DogObjCtrl.DogConfig != null ? this.DogObjCtrl.DogConfig.Deceleration * SKID_SCALE : 0f;

    // Bản mới: lấy đà và hãm lại từ từ. SO để Acceleration, Deceleration = 0 thì đổi tốc độ tức thì như cũ
    protected virtual float GetSmoothSpeed(float speed)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        float rate = config == null ? 0f : speed > this._Speed ? config.Acceleration : config.Deceleration;

        // Lúc gầm và vồ thì ghì chân phanh gấp, không trượt sát vào player
        if (speed < this._Speed && this.DogObjCtrl.DogBrain.CurrentState == DogState.Attack) rate = this.SkidDeceleration;

        this._Speed = rate > 0f ? Mathf.MoveTowards(this._Speed, speed, rate * Time.fixedDeltaTime) : speed;
        return this._Speed;
    }

    // Bản mới: chó lách qua nhau chứ không chặn cứng nhau. Hai con chạy nối đuôi thì con sau tạt sang một bên, không phanh lại
    protected virtual void KeepApart()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        if (config == null || config.SeparateRadius <= 0f) return;

        if (!this._IsInPack)
        {
            this._IsInPack = true;
            DogPack.Enter(this.DogObjCtrl);
        }

        // Đang đứng (thở, choáng, vồ) thì không bị đẩy đi
        if (this._Speed < MIN_SPEED_TO_SEPARATE) return;

        Vector2 push = DogPack.GetSeparation(this.DogObjCtrl, config.SeparateRadius);
        if (push == Vector2.zero) return;

        Vector2 heading = this.DogObjCtrl.AIPath.desiredVelocity;
        if (heading.sqrMagnitude > 0.25f)
        {
            heading.Normalize();
            float against = Vector2.Dot(push, heading);

            if (against < 0f)
            {
                Vector2 side = new Vector2(-heading.y, heading.x);
                float sign = Vector2.Dot(push, side) < 0f ? -1f : 1f;
                push += (side * sign + heading) * -against;
            }
        }

        float speed = Mathf.Min(config.SeparateSpeed, this._Speed);
        this.DogObjCtrl.AIPath.Move(Vector2.ClampMagnitude(push, 1f) * speed * Time.fixedDeltaTime);
    }

    private const float MIN_SPEED_TO_SEPARATE = 0.5f;
    private const float MAX_REPATH_TIME = 0.4f;

    public Vector2 GetFacingDirection()
    {
        float sign = Mathf.Sign(this.DogObjCtrl.DogModel.transform.localScale.x);
        return new Vector2(sign, 0f);
    }

}
