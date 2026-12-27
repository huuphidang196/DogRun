using UnityEngine;

/// <summary>Trống bỏi rơi xuống đất kêu tùng tùng: chó ở gần quên Tí một lúc rồi chạy tới chỗ có tiếng.</summary>
public static class RattleDrumLure
{
    private const float RANGE = 16f;
    private const float FORGET_TIME = 2.4f;

    public static void Play(Vector2 position)
    {
        AudioManager.PlayAt(SoundId.DRUM, position, 8f, 34f);
        PuffFx.Play(position + Vector2.up * .3f, "ui_sao", .34f);
        if (DogYard.Instance == null) return;

        foreach (DogObjCtrl dog in DogYard.Instance.Dogs)
        {
            if (!dog.gameObject.activeInHierarchy || Vector2.Distance(dog.transform.position, position) > RANGE) continue;

            // Đang giữa cú vồ thì không kịp ngoái lại
            if (dog.DogBrain.CurrentState == DogState.Attack || dog.DogReceiver.IsStun) continue;

            if (dog.DogVision != null) dog.DogVision.Blind(FORGET_TIME);
            dog.DogBrain.ReceiveAlert(null, position + DogPack.GetGatherOffset(dog, 1.4f));
        }
    }
}
