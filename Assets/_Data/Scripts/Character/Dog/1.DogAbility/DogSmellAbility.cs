
using UnityEngine;

public class DogSmellAbility : DogAbilityBase
{
    [Header("Smell")]
    [SerializeField] private LayerMask _TargetMask;

    private float _ScanTimer;

    protected override void Update()
    {
        base.Update();

        if (this.DogObjCtrl == null) return;

        // Tí đang nấp, hoặc con này không thèm món Tí đang ôm
        if (HideSpot.IsHidden || DogHunger.IsActive && !DogHunger.IsHungry(this.DogObjCtrl))
        {
            this.DogObjCtrl.DogInputData.ClearSmellResult();
            return;
        }

        if (this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
        {
            this.DogObjCtrl.DogInputData.ClearSmellResult();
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

        this.ScanSmell();
    }

    protected virtual void ScanSmell()
    {
        float range =
            this.DogObjCtrl.DogConfig.InspectionRange;

        Collider2D target = Physics2D.OverlapCircle(
            this.DogObjCtrl.transform.position,
            range,
            this._TargetMask
        );

        this.DogObjCtrl.DogInputData.SetSmellResult(
            target != null,
            target != null ? target.transform : null
        );
    }
}
