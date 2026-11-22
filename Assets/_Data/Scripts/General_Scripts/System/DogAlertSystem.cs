
using System;
using UnityEngine;

public class DogAlertSystem : StandMonoBehaviour
{
    public static event Action<Vector2> OnDogAlert;

    public static void BroadcastAlert(Vector2 alarmPosition)
    {
        OnDogAlert?.Invoke(alarmPosition);
    }
}
