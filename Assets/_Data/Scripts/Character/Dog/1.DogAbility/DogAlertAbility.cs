
using UnityEngine;

public class DogAlertAbility : DogAbilityBase
{
    private bool _HasAlerted;

    protected override void Update()
    {
        base.Update();

        if (this.DogObjCtrl == null) return;

        bool detected =
            this.DogObjCtrl.DogInputData.VisionDetected;

        // Mất dấu Player: cho phép phát cảnh báo ở lần phát hiện tiếp theo.
        if (!detected)
        {
            this._HasAlerted = false;
            return;
        }

        if (this._HasAlerted) return;

        this.BroadcastAlert();
    }

    protected virtual void BroadcastAlert()
    {
        if (this.DogObjCtrl.DogConfig == null) return;

        Vector2 alarmPosition =
            this.DogObjCtrl.transform.position;

        DogAlertSystem.BroadcastAlert(alarmPosition);

        this._HasAlerted = true;
    }
}
