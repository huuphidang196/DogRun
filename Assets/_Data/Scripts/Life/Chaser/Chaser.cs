using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Con vật rượt Tí: ngỗng, gà chọi, trâu, ong. Mỗi loại một kiểu đuổi và một cách thoát (xem ChaserSO).
/// Bị bắt không phải đi tiêm, chỉ rơi món đồ đang ôm hoặc rơi ít xu.
/// </summary>
public class Chaser : MonoBehaviour
{
    private enum State { Roam, Chase, Rest, Windup, Charge, Dizzy, Kick, Leave }

    private static readonly List<Chaser> _All = new List<Chaser>();

    private const float CALM_TIME = 4f;
    private const float LINE_GAP = 1.25f;
    private const float TRAIL_STEP = .3f;
    private const float KICK_TIME = .42f;
    private const float KICK_DISTANCE = 2.9f;
    private const float WATER_DISTANCE = 2.6f;
    private const float CLOSE_DISTANCE = 2.6f;

    private ChaserSO _Config;
    private ActorView _View;
    private PathWalker _Walker;
    private BeeSwarm _Swarm;
    private List<Chaser> _Flock;
    private int _FlockIndex;
    private readonly List<Vector2> _Trail = new List<Vector2>();

    private State _State = State.Roam;
    private Vector2 _Home;
    private float _RoamRadius;
    private float _Timer;
    private float _BurstLeft;
    private float _CalmUntil;
    private float _VoiceTimer;
    private float _HiddenTimer;
    private Vector2 _Direction;
    private float _Moved;

    public ChaserSO Config => this._Config;
    public Vector2 Foot => this.transform.position;
    public bool IsHunting => this._State != State.Roam && this._State != State.Leave;

    public static Chaser Create(ChaserSO config, Vector2 foot, float roamRadius)
    {
        GameObject root;
        ActorView view = null;
        BeeSwarm swarm = null;

        if (config.Kind == ChaserKind.Bee)
        {
            root = WorldProp.Root("Ran_Duoi_" + config.Id, foot);
            swarm = root.AddComponent<BeeSwarm>();
        }
        else
        {
            view = ActorView.Create(config.Actor, foot, null, "Ran_Duoi_" + config.Id);
            root = view.gameObject;
        }

        Chaser chaser = root.AddComponent<Chaser>();
        chaser._Config = config;
        chaser._View = view;
        chaser._Swarm = swarm;
        chaser._Walker = root.AddComponent<PathWalker>();
        chaser._Home = foot;
        chaser._RoamRadius = roamRadius;
        chaser._BurstLeft = config.BurstTime;

        if (config.IsSlipperWorks)
        {
            ThrowTarget target = root.AddComponent<ThrowTarget>();
            target.SetUp(1.1f, Vector2.up * .4f, false, 11f);
            target.Condition = () => chaser.IsHunting && chaser._State != State.Dizzy;
            target.OnHit += chaser.HandleSlipper;
        }

        return chaser;
    }

    public virtual void SetFlock(List<Chaser> flock, int index)
    {
        this._Flock = flock;
        this._FlockIndex = index;
    }

    protected virtual void OnEnable() => _All.Add(this);
    protected virtual void OnDisable() => _All.Remove(this);

    /// <summary>Có con nào đang đuổi ở quanh đây không (tính cả chó).</summary>
    public static bool IsAnyHunting(Vector2 position, float range)
    {
        foreach (Chaser chaser in _All)
            if (chaser.IsHunting && (chaser.Foot - position).sqrMagnitude <= range * range) return true;

        return DogPack.ChaserCount > 0 && DogYard.Instance != null &&
               DogYard.Instance.Dogs.Exists(x => x.gameObject.activeInHierarchy && x.DogBrain.CurrentState == DogState.Chase &&
                                                 ((Vector2)x.transform.position - position).sqrMagnitude <= range * range);
    }

    public static Chaser FindHunting(Vector2 position, float range)
    {
        Chaser best = null;
        float bestDistance = range;

        foreach (Chaser chaser in _All)
        {
            if (!chaser.IsHunting || chaser._State == State.Dizzy) continue;
            float distance = Vector2.Distance(chaser.Foot, position);
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = chaser;
        }

        return best;
    }

    /// <summary>Bị chó đi cùng doạ: bỏ về nhà, time giây sau mới dám đuổi lại.</summary>
    public virtual void Scare(float time)
    {
        this.GiveUp();
        this._CalmUntil = Time.time + time;
        PuffFx.Play(this.Foot + Vector2.up * .6f);
    }

    /// <summary>Bị chặn đường: khựng lại time giây.</summary>
    public virtual void Hold(float time)
    {
        this._State = State.Rest;
        this._Timer = time;
        this._Walker.Stop();
        if (this._View != null) this._View.Lift = 0f;
    }

    /// <summary>Bị chọc giận: đuổi ngay dù Tí đang ở đâu.</summary>
    public virtual void Alert()
    {
        if (this._State != State.Roam) return;

        this._CalmUntil = 0f;
        this.StartChase();
    }

    protected virtual void StartChase()
    {
        this._State = State.Chase;
        this._BurstLeft = this._Config.BurstTime;
        this._Timer = 0f;
        this._VoiceTimer = 0f;
        this._HiddenTimer = 0f;
        if (this._Config.Kind == ChaserKind.Buffalo) this.StartWindup();
    }

    protected virtual void Update()
    {
        if (PlayerCtrl.Instance == null || Time.deltaTime <= 0f) return;

        Vector2 player = WorldProp.PlayerFoot;
        float distance = Vector2.Distance(this.Foot, player);

        if (this.IsHunting)
        {
            this.TickVoice();
            if (this.ShouldGiveUp(player)) this.GiveUp();
        }

        switch (this._State)
        {
            case State.Roam: this.TickRoam(distance); break;
            case State.Chase: this.TickChase(player, distance); break;
            case State.Rest: this.TickRest(); break;
            case State.Windup: this.TickWindup(player); break;
            case State.Charge: this.TickCharge(distance); break;
            case State.Dizzy: this.TickDizzy(); break;
            case State.Kick: this.TickKick(distance); break;
            case State.Leave: this.TickLeave(); break;
        }
    }

    // =========================================================
    // ĐI LẠI, THẤY TÍ
    // =========================================================

    protected virtual void TickRoam(float distance)
    {
        if (Time.time >= this._CalmUntil && distance <= this._Config.SightRange && !HideSpot.IsHidden && !AreaManager.IsSafeForAnimals())
        {
            // Cả đàn cùng đuổi
            if (this._Flock != null) foreach (Chaser other in this._Flock) other.Alert();
            this.Alert();
            return;
        }

        if (!this._Walker.IsArrived) return;

        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;

        this._Timer = Random.Range(1.5f, 4f);
        this._Walker.MoveSpeed = this._Config.WalkSpeed;
        if (PathWalker.TryGetWalkable(this._Home + Random.insideUnitCircle * this._RoamRadius, 2f, out Vector2 point)) this._Walker.GoTo(point);
    }

    protected virtual bool ShouldGiveUp(Vector2 player)
    {
        if (Vector2.Distance(player, this._Home) > this._Config.GiveUpRange) return true;
        if (AreaManager.IsSafeForAnimals()) return true;

        // Ong sợ nước, các con khác không bước lên cầu gỗ
        if (this._Config.Kind == ChaserKind.Bee) return ChaserSpawner.IsNearWater(player, WATER_DISTANCE);
        if (this._Config.Kind == ChaserKind.Goose && ChaserSpawner.IsOnBridge(player)) return true;

        this._HiddenTimer = HideSpot.IsHidden ? this._HiddenTimer + Time.deltaTime : 0f;
        return this._HiddenTimer > 2.2f;
    }

    protected virtual void GiveUp()
    {
        this._State = State.Leave;
        this._CalmUntil = Time.time + CALM_TIME;
        if (this._View != null) { this._View.StopSpecial(); this._View.Lift = 0f; }
        this._Walker.MoveSpeed = this._Config.WalkSpeed * 2f;
        this._Walker.GoTo(PathWalker.TryGetWalkable(this._Home, 3f, out Vector2 home) ? home : this._Home);
    }

    protected virtual void TickLeave()
    {
        if (this._Walker.IsArrived) this._State = State.Roam;
    }

    // =========================================================
    // ĐUỔI
    // =========================================================

    protected virtual void TickChase(Vector2 player, float distance)
    {
        this._Walker.MoveSpeed = this._Config.RunSpeed;

        if (!this.StepClose(player, distance))
        {
            if (this._Config.Kind == ChaserKind.Goose) this.FollowLine(player);
            else this._Walker.GoTo(player);
        }

        if (this._Config.Kind == ChaserKind.Cock)
        {
            if (distance < KICK_DISTANCE && this._BurstLeft < this._Config.BurstTime - .4f)
            {
                this.StartKick(player);
                return;
            }

            this._BurstLeft -= Time.deltaTime;
            if (this._BurstLeft <= 0f)
            {
                this._State = State.Rest;
                this._Timer = this._Config.RestTime;
                this._Walker.Stop();
                this._View.ShowSpecial(1, this._Config.RestTime);
                return;
            }
        }

        if (distance <= this._Config.CatchRange) this.Catch();
    }

    // Tới sát rồi thì đi thẳng tới, không theo lưới đường nữa: Tí đứng nép ở mép cỏ, sát hàng rào cũng không thoát.
    // Có tường hay mặt nước chắn giữa thì vẫn phải vòng theo đường (riêng ong bay qua được)
    protected virtual bool StepClose(Vector2 player, float distance)
    {
        if (distance > CLOSE_DISTANCE) return false;

        if (this._Config.Kind != ChaserKind.Bee)
        {
            RaycastHit2D wall = Physics2D.Linecast(this.Foot, player, LayerMask.GetMask("Obstacle", "Water"));
            if (wall.collider != null && !wall.collider.CompareTag("Grass")) return false;
        }

        this._Walker.Stop();
        Vector2 next = Vector2.MoveTowards(this.Foot, player, this._Config.RunSpeed * Time.deltaTime);
        this.transform.position = new Vector3(next.x, next.y, this.transform.position.z);
        return true;
    }

    // Con đầu đàn chạy tới Tí, các con sau chạy đúng vết của con đầu đàn nên cả đàn thành một hàng
    protected virtual void FollowLine(Vector2 player)
    {
        Chaser leader = this._Flock != null && this._Flock.Count > 0 ? this._Flock[0] : this;

        if (leader == this || leader == null || !leader.IsHunting)
        {
            this._Walker.GoTo(player);
            if (this._Trail.Count == 0 || (this._Trail[this._Trail.Count - 1] - this.Foot).sqrMagnitude > TRAIL_STEP * TRAIL_STEP) this._Trail.Add(this.Foot);
            if (this._Trail.Count > 60) this._Trail.RemoveAt(0);
            return;
        }

        int back = Mathf.RoundToInt(this._FlockIndex * LINE_GAP / TRAIL_STEP);
        int index = leader._Trail.Count - 1 - back;
        this._Walker.MoveSpeed = this._Config.RunSpeed * 1.08f;
        this._Walker.GoTo(index >= 0 ? leader._Trail[index] : leader.Foot);
    }

    protected virtual void TickRest()
    {
        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;

        this._State = State.Chase;
        this._BurstLeft = this._Config.BurstTime;
    }

    // =========================================================
    // GÀ CHỌI: NHẢY ĐÁ
    // =========================================================

    protected virtual void StartKick(Vector2 player)
    {
        this._State = State.Kick;
        this._Timer = 0f;
        this._Direction = (player - this.Foot).normalized;
        this._Walker.Stop();
        this._View.Face(this._Direction.x);
        this._View.ShowSpecial(0, KICK_TIME + .1f);
        AudioManager.PlayFollow(SoundId.COCK, this.transform, 6f, 24f);
    }

    protected virtual void TickKick(float distance)
    {
        this._Timer += Time.deltaTime;
        float progress = Mathf.Clamp01(this._Timer / KICK_TIME);

        this.MoveBy(this._Direction * (KICK_DISTANCE + .6f) / KICK_TIME * Time.deltaTime);
        this._View.Lift = Mathf.Sin(progress * Mathf.PI) * 1.1f;

        if (distance <= this._Config.CatchRange)
        {
            this._View.Lift = 0f;
            this.Catch();
            return;
        }

        if (progress < 1f) return;

        this._View.Lift = 0f;
        this._State = State.Rest;
        this._Timer = this._Config.RestTime * .7f;
        this._View.ShowSpecial(1, this._Timer);
    }

    // =========================================================
    // TRÂU: HÚC THẲNG
    // =========================================================

    protected virtual void StartWindup()
    {
        this._State = State.Windup;
        this._Timer = this._Config.ChargeWindup;
        this._Walker.Stop();
        this._View.ShowSpecial(0, this._Config.ChargeWindup);
        AudioManager.PlayFollow(SoundId.BUFFALO, this.transform, 8f, 30f);
    }

    protected virtual void TickWindup(Vector2 player)
    {
        this._View.Face(player.x - this.Foot.x);
        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;

        this._State = State.Charge;
        this._Direction = (player - this.Foot).normalized;
        this._Moved = 0f;
    }

    protected virtual void TickCharge(float distance)
    {
        Vector2 step = this._Direction * this._Config.ChargeSpeed * Time.deltaTime;
        this._View.Face(this._Direction.x);

        if (distance <= this._Config.CatchRange)
        {
            this.Catch();
            return;
        }

        if (!this.MoveBy(step))
        {
            // Húc vào nhà, vào cây thì choáng
            this._State = State.Dizzy;
            this._Timer = this._Config.DizzyTime;
            this._View.ShowSpecial(1, this._Config.DizzyTime);
            CameraShake.Shake(.22f, .25f);
            AudioManager.PlayAt(SoundId.HIT_DOG, this.Foot, 8f, 28f);
            return;
        }

        this._Moved += step.magnitude;
        if (this._Moved >= this._Config.ChargeDistance) this.StartWindup();
    }

    protected virtual void TickDizzy()
    {
        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;

        if (this._Config.Kind == ChaserKind.Buffalo) this.StartWindup();
        else
        {
            this._State = State.Chase;
            this._BurstLeft = this._Config.BurstTime;
        }
    }

    // Đi thẳng, không theo lưới đường: phía trước không đi được thì trả về false
    protected virtual bool MoveBy(Vector2 step)
    {
        Vector2 next = this.Foot + step;
        if (!PathWalker.TryGetWalkable(next + step.normalized * .4f, 1.1f, out Vector2 _)) return false;

        this.transform.position = new Vector3(next.x, next.y, this.transform.position.z);
        return true;
    }

    // =========================================================
    // BẮT ĐƯỢC, BỊ NÉM TRÚNG
    // =========================================================

    protected virtual void Catch()
    {
        if (HideSpot.IsHidden || PlayerCtrl.Instance.PlayerReceiver != null && PlayerCtrl.Instance.PlayerReceiver.IsProtected) return;

        if (this._View != null) this._View.ShowSpecial(0, .5f);
        if (!CompanionManager.TryShield()) PlayerHurt.Play(this.Foot, this._Config);

        // Một con mổ trúng thì cả đàn thôi
        if (this._Flock != null) foreach (Chaser other in this._Flock) other.GiveUp();
        this.GiveUp();
    }

    protected virtual void HandleSlipper(Vector2 direction)
    {
        if (this._View != null) this._View.Lift = 0f;
        this._State = State.Dizzy;
        this._Timer = this._Config.StunTime;
        this._Walker.Stop();
        if (this._View != null) this._View.ShowSpecial(1, this._Config.StunTime);
        PuffFx.Play(this.Foot + Vector2.up * .8f);
        AudioManager.PlayAt(SoundId.HIT_DOG, this.Foot, 5f, 24f);
        GameSettings.Tap(30);
    }

    protected virtual void TickVoice()
    {
        this._VoiceTimer -= Time.deltaTime;
        if (this._VoiceTimer > 0f || string.IsNullOrEmpty(this._Config.Voice)) return;

        this._VoiceTimer = Random.Range(.9f, 1.8f);
        if (AudioManager.CountPlaying(this._Config.Voice) < 2) AudioManager.PlayFollow(this._Config.Voice, this.transform, 6f, 26f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _All.Clear();
}
