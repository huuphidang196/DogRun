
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
        float range =
            this.DogObjCtrl.DogConfig.InspectionRange * 2f;

        Collider2D target = Physics2D.OverlapCircle(
            this.DogObjCtrl.transform.position,
            range,
            this._TargetMask
        );

        this.DogObjCtrl.DogInputData.SetHearingResult(
            target != null,
            target != null ? target.transform : null
        );
    }
}
