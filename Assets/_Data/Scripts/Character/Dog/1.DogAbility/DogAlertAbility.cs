using UnityEngine;

public class DogAlertAbility : DogAbilityBase
{
    [SerializeField] private bool _HasAlerted;

    [SerializeField] private float _AlertTimer;

    [SerializeField] private float _AlertTimeInterval;

    protected override void Start()
    {
        base.Start();

        // Lấy thời gian từ DogConfigSO
        if (this.DogObjCtrl == null) return;
        if (this.DogObjCtrl.DogConfig == null) return;

        this._AlertTimeInterval =  this.DogObjCtrl.DogConfig.DogAbilityTimer;
    }
    protected override void Update()
    {
        base.Update();

        if (this.DogObjCtrl == null) return;
        if (this.DogObjCtrl.DogInputData == null) return;

        bool detected = this.DogObjCtrl.DogInputData.VisionDetected;

        // Mất dấu Player
        if (!detected)
        {
            this._HasAlerted = false;
            this._AlertTimer = 0f;
            return;
        }

        // Chưa phát cảnh báo: phát ngay lập tức
        if (!this._HasAlerted)
        {
            this.BroadcastAlert();
            return;
        }

        // Đếm thời gian gửi cảnh báo tiếp theo
        this._AlertTimer += Time.deltaTime;

        if (this._AlertTimer < this._AlertTimeInterval) return;

        this._AlertTimer = 0f;

        this.BroadcastAlert();
    }

    protected virtual void BroadcastAlert()
    {
        if (this.DogObjCtrl.DogConfig == null) return;

        Vector2 alarmPosition =
            this.DogObjCtrl.transform.position;

        // Bản mới: chỉ đúng chỗ player đang đứng
        if (this.DogObjCtrl.DogConfig.AlarmPlayerPosition &&
            this.DogObjCtrl.DogInputData.Target != null)
        {
            alarmPosition = this.DogObjCtrl.DogInputData.Target.position;
        }

        DogAlertSystem.BroadcastAlert(this.DogObjCtrl, alarmPosition);

        this._HasAlerted = true;
    }
}
