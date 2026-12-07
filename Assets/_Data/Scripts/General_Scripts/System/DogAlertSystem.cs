
using System;
using UnityEngine;

public class DogAlertSystem : StandMonoBehaviour
{
    // sender: con chó phát cảnh báo (để bên nhận bỏ qua cảnh báo của chính mình)
    public static event Action<DogObjCtrl, Vector2> OnDogAlert;

    public static void BroadcastAlert(DogObjCtrl sender, Vector2 alarmPosition)
    {
        OnDogAlert?.Invoke(sender, alarmPosition);
    }
}
