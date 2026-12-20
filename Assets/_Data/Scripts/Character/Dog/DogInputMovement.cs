using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DogInputMovement : ObjInputMovement
{
    public DogObjCtrl DogObjCtrl => this._ObjCtrl as DogObjCtrl;

    // Dự phòng khi thiếu DogObjCtrl hoặc DogConfigSO
    private const float DEFAULT_SPEED_CHASE = 5f;
    private const float DEFAULT_SPEED_INSPECTION = 2f;
    private const float DEFAULT_SPEED_PATROL = 1f;
    private const float DEFAULT_SPEED_RETURN_HOME = 1f;

    //Read data speed from scriptable_Obj (DogConfigSO in DogObjCtrl)
    public float Speed_Chase => //Run
        this.TryGetDogConfig(out DogConfigSO config) ? config.SpeedChase : DEFAULT_SPEED_CHASE;

    public float Speed_Inspection => //Walk
        this.TryGetDogConfig(out DogConfigSO config) ? config.SpeedInspection : DEFAULT_SPEED_INSPECTION;

    public float Speed_Patrol => //Walk
        this.TryGetDogConfig(out DogConfigSO config) ? config.SpeedPatrol : DEFAULT_SPEED_PATROL;

    public float Speed_ReturnHome => //Walk
        this.TryGetDogConfig(out DogConfigSO config) ? config.SpeedReturnHome : DEFAULT_SPEED_RETURN_HOME;

    protected virtual bool TryGetDogConfig(out DogConfigSO config)
    {
        config = null;

        if (this.DogObjCtrl == null)
        {
            Debug.LogError("DogInputMovement: DogObjCtrl is null, using default speed", this.gameObject);
            return false;
        }

        config = this.DogObjCtrl.DogConfig;

        if (config == null)
        {
            Debug.LogError("DogInputMovement: DogConfigSO is null, using default speed", this.gameObject);
            return false;
        }

        return true;
    }

    public virtual bool CheckInsidePatrolArea()
    {
        if (this.DogObjCtrl == null) return false;

        return InputManagerInstance.Instance.CheckInsidePatrolArea(this.DogObjCtrl.transform.position);
    }

    public virtual void ChangeSpeedData(DogState dogState)
    {
        switch (dogState)
        {
            case DogState.Idle:
            case DogState.Attack:
            case DogState.Stun:
            case DogState.Sleep:
                this._Output_Velocity = Vector2.zero;
                break;
            case DogState.Patrol:
            case DogState.Search:
                this._Output_Velocity = new Vector2(this.Speed_Patrol, 0);
                break;
            case DogState.Inspect:       
                this._Output_Velocity = new Vector2(this.Speed_Inspection, 0);
                break;
            case DogState.Chase:
                this._Output_Velocity = new Vector2(this.Speed_Chase, 0);
                break;
            case DogState.ReturnHome:
                this._Output_Velocity = new Vector2(this.Speed_ReturnHome, 0);
                break;
            default:
                break;
        }
    }
    public virtual void ChangeSpeed(float speed)
    {
        this._Output_Velocity = new Vector2(speed, 0f);
    }
    public override Vector2 OutputMovement()
    {
        return this._Output_Velocity;// * this.DogObjCtrl.DogMovementNavigation.Rigidbody2D.velocity;
    }


}
