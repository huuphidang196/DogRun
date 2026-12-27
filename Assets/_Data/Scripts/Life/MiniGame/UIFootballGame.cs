using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Đá phạt: vòng ngắm chạy qua lại trước khung thành, bấm là sút. Tèo giữ gôn cũng chạy qua lại, sút vào chỗ trống thì vào.
/// </summary>
public class UIFootballGame : UIMiniGame
{
    private const int SHOTS = 5;

    [Header("Đá bóng")]
    [SerializeField] protected Button _ButtonShoot;
    [SerializeField] protected RectTransform _Aim;
    [SerializeField] protected RectTransform _Ball;
    [SerializeField] protected Image _Keeper;
    [Tooltip("Đứng chờ 1, đứng chờ 2, bay sang trái, bay sang phải, ôm bóng, buồn")]
    [SerializeField] protected List<Sprite> _KeeperFrames = new List<Sprite>();
    [SerializeField] protected float _KeeperHeight = 210f;
    [Tooltip("Nửa bề ngang khung thành")]
    [SerializeField] protected float _GoalHalf = 280f;
    [SerializeField] protected float _GoalY = 90f;
    [SerializeField] protected float _KeeperY = -10f;
    [SerializeField] protected Vector2 _BallHome = new Vector2(0f, -330f);
    [Tooltip("Tèo với tới được chừng này sang mỗi bên")]
    [SerializeField] protected float _KeeperReach = 118f;
    [SerializeField] protected float _AimSpeed = 1.05f;

    private int _Left;
    private int _Shot;
    private float _Time;
    private float _KeeperX;
    private bool _IsFlying;

    protected override void Start()
    {
        base.Start();
        this._ButtonShoot.onClick.AddListener(this.Shoot);
    }

    protected override void PrepareStage()
    {
        this._Left = SHOTS;
        this._Shot = 0;
        this._Time = 0f;
        this._IsFlying = false;
        this._KeeperX = 0f;
        this.ResetBall();
        this.ShowKeeper(0);
        this.ShowLeft();
    }

    protected override void StartRound() => this.PrepareStage();

    protected virtual void ShowLeft() => this._TextInfo.text = string.Format(LanguageManager.Get("game.shots"), this._Left);

    protected virtual void ResetBall()
    {
        this._Ball.anchoredPosition = this._BallHome;
        this._Ball.localScale = Vector3.one;
        this._Ball.SetSiblingIndex(this._Keeper.transform.GetSiblingIndex() + 1);
        this._Aim.gameObject.SetActive(true);
    }

    protected virtual void ShowKeeper(int frame)
    {
        Sprite sprite = this._KeeperFrames[frame];
        this._Keeper.sprite = sprite;

        // Mọi khung cùng tỉ lệ với khung đứng chờ
        float scale = this._KeeperHeight / this._KeeperFrames[0].rect.height;
        this._Keeper.rectTransform.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height) * scale;
        this._Keeper.rectTransform.anchoredPosition = new Vector2(this._KeeperX, this._KeeperY);
    }

    protected override void TickRound(float deltaTime)
    {
        if (this._IsFlying) return;

        this._Time += deltaTime;
        float aim = Mathf.Sin(this._Time * this._AimSpeed * (1f + .12f * this._Shot) * Mathf.PI) * (this._GoalHalf - 34f);
        this._Aim.anchoredPosition = new Vector2(aim, this._GoalY + 26f * Mathf.Sin(this._Time * 2.3f));

        // Tèo chạy qua lại nhanh dần, nhịp khác với vòng ngắm nên lúc nào cũng có chỗ hở
        this._KeeperX = Mathf.Sin(this._Time * (1.35f + .18f * this._Shot) + 1.1f) * this._GoalHalf * .58f;
        this.ShowKeeper((int)(this._Time * 5f) % 2);
    }

    protected virtual void Shoot()
    {
        if (!this.IsPlaying || this._IsFlying || this._Left <= 0) return;

        this._IsFlying = true;
        this._Left--;
        this._Shot++;
        this.ShowLeft();
        this.StartCoroutine(this.ShootRoutine(this._Aim.anchoredPosition));
    }

    protected virtual IEnumerator ShootRoutine(Vector2 target)
    {
        const float TIME = .46f;
        AudioManager.Play(SoundId.KICK);
        this._Aim.gameObject.SetActive(false);

        float side = target.x - this._KeeperX;
        bool isSaved = Mathf.Abs(side) <= this._KeeperReach;
        float dive = isSaved ? side * .8f : Mathf.Sign(side) * this._KeeperReach * .6f;
        float from = this._KeeperX;
        Vector2 ballFrom = this._Ball.anchoredPosition;

        for (float passed = 0f; passed < TIME; passed += DeltaTime)
        {
            float progress = passed / TIME;
            this._Ball.anchoredPosition = Vector2.Lerp(ballFrom, target, progress) + Vector2.up * Mathf.Sin(progress * Mathf.PI) * 60f;
            this._Ball.localScale = Vector3.one * Mathf.Lerp(1f, .5f, progress);
            this._Ball.localRotation = Quaternion.Euler(0f, 0f, -progress * 540f * Mathf.Sign(target.x + .01f));

            if (progress > .28f)
            {
                float lean = Mathf.Clamp01((progress - .28f) / .72f);
                this._KeeperX = from + dive * lean;
                this.ShowKeeper(Mathf.Abs(side) < 34f ? 0 : side < 0f ? 2 : 3);
            }

            yield return null;
        }

        // Vào lưới thì quả bóng nằm sau lưng Tèo
        if (!isSaved) this._Ball.SetSiblingIndex(this._Keeper.transform.GetSiblingIndex());

        if (isSaved)
        {
            this.ShowKeeper(4);
            this._Ball.localScale = Vector3.zero;
            AudioManager.Play(SoundId.POP);
        }
        else
        {
            this.SetScore(this.Score + 1);
            this.ShowKeeper(5);
            AudioManager.Play(SoundId.CHEER);
            GameSettings.Tap(45);
        }

        yield return new WaitForSecondsRealtime(1f);

        this.ResetBall();
        this._IsFlying = false;
        if (this._Left <= 0) this.EndRound();
    }
}
