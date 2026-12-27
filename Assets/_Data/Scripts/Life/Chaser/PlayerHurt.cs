using System.Collections;
using UnityEngine;

/// <summary>
/// Tí bị mổ, bị đá, bị húc, bị ong đốt: bật lùi, đứng khựng một nhịp, rơi món đang ôm hoặc rơi ít xu.
/// Không phải đi tiêm như bị chó cắn.
/// </summary>
public class PlayerHurt : Singleton<PlayerHurt>
{
    private const float PUSH_TIME = .28f;

    [SerializeField] protected float _PushDistance = 1.8f;

    public static void Play(Vector2 from, ChaserSO config)
    {
        if (Instance != null) Instance.Run(from, config);
    }

    protected virtual void Run(Vector2 from, ChaserSO config)
    {
        PlayerCtrl player = PlayerCtrl.Instance;

        AudioManager.Play(SoundId.OUCH);
        GameSettings.Vibrate();
        CameraShake.Shake(.16f, .2f);
        player.PlayerReceiver?.StartProtect();
        PlayerBuff.Lock(PUSH_TIME + .12f);
        PlayerBuff.Slow(config.SlowFactor, config.SlowTime);
        this.StartCoroutine(this.PushRoutine(from, config.Kind == ChaserKind.Buffalo ? 1.7f : 1f));

        if (QuestManager.IsWorking)
        {
            QuestManager.Instance.HandleCaught(config.CatchKey);
            return;
        }

        int lose = Mathf.Min(config.LoseMoney, player.PlayerWallet.Money);
        if (lose > 0) player.PlayerWallet.SpendMoney(lose);
        UIToast.Show(LanguageManager.Get("hurt." + config.Id) + (lose > 0 ? " " + string.Format(LanguageManager.Get("hurt.lose"), lose) : ""));
    }

    protected virtual IEnumerator PushRoutine(Vector2 from, float power)
    {
        Rigidbody2D body = PlayerCtrl.Instance.ObjMovement.Rigidbody2D;
        Vector2 direction = WorldProp.PlayerFoot - from;
        direction = direction.sqrMagnitude > .01f ? direction.normalized : Vector2.right;

        for (float time = 0f; time < PUSH_TIME; time += Time.fixedDeltaTime)
        {
            // Đi bằng MovePosition để không xuyên qua tường
            float speed = this._PushDistance * power / PUSH_TIME * (1f - time / PUSH_TIME) * 2f;
            RaycastHit2D hit = Physics2D.CircleCast(body.position, .3f, direction, speed * Time.fixedDeltaTime + .1f, LayerMask.GetMask("Obstacle", "Environment", "Water"));
            if (hit.collider != null && !hit.collider.isTrigger) break;

            body.position += direction * speed * Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
    }
}
