
using UnityEngine;

public class DogHearingAbility : DogAbilityBase
{
    [Header("Hearing")]
    [SerializeField] private LayerMask _TargetMask;

    private float _ScanTimer;

    protected override void Update()
    {
        base.Update();

        if (this.DogObjCtrl == null) return;

        // Tí đang nấp, hoặc con này không thèm món Tí đang ôm
        if (HideSpot.IsHidden || DogHunger.IsActive && !DogHunger.IsHungry(this.DogObjCtrl))
        {
            this.DogObjCtrl.DogInputData.ClearHearingResult();
            return;
        }

        if (!this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
        {
            this.DogObjCtrl.DogInputData.ClearHearingResult();
            this._ScanTimer = 0f;
            return;
        }

        if (this.DogObjCtrl.DogConfig == null) return;

        this._ScanTimer -= Time.deltaTime;

        if (this._ScanTimer > 0f) return;

        this._ScanTimer = Mathf.Max(
            0.05f,
            this.DogObjCtrl.DogConfig.ScanInterval
        );

        this.ScanHearing();
    }

    protected virtual void ScanHearing()
    {
        float range = this.DogObjCtrl.DogConfig.HearRange > 0f
            ? this.DogObjCtrl.DogConfig.HearRange
            : this.DogObjCtrl.DogConfig.InspectionRange * 2f;

        // Bản mới: nghe xa hay gần tuỳ player đang chạy, đi nhẹ hay đứng yên
        if (this.DogObjCtrl.DogConfig.HearByNoise)
            range *= PlayerNoise.Level * DayEffects.DogSense;

        if (range <= 0.01f)
        {
            this.DogObjCtrl.DogInputData.ClearHearingResult();
            return;
        }

        Collider2D target = Physics2D.OverlapCircle(
            this.DogObjCtrl.transform.position,
            range,
            this._TargetMask
        );

        this.DogObjCtrl.DogInputData.SetHearingResult(
            target != null,
            target != null ? target.transform : null
        );

        this.BarkForOthers(target);
    }

    private float _NextBarkTime;

    // Bản mới (CanAlertOthers trong SO): nghe thấy player thì sủa gọi các con khác tới chỗ đó
    protected virtual void BarkForOthers(Collider2D target)
    {
        if (target == null || !this.DogObjCtrl.DogConfig.CanAlertOthers) return;
        if (Time.time < this._NextBarkTime) return;

        this._NextBarkTime = Time.time + Mathf.Max(1f, this.DogObjCtrl.DogConfig.DogAbilityTimer);

        DogAlertSystem.BroadcastAlert(this.DogObjCtrl, target.transform.position);
    }
}
