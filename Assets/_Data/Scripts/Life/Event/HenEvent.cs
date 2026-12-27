using System.Collections.Generic;
using UnityEngine;

/// <summary>Gà xổng chuồng: bắt lại đủ mấy con đang chạy lung tung.</summary>
public class HenEvent : SurpriseEvent
{
    [SerializeField] protected int _Count = 4;
    private readonly List<RunawayAnimal> _Hens = new List<RunawayAnimal>();

    public override string GetText() => base.GetText() + "   " + (this._Count - this._Hens.Count) + "/" + this._Count;

    public override void Begin()
    {
        base.Begin();
        this._Hens.Clear();

        for (int i = 0; i < this._Count; i++)
        {
            Vector2 want = WorldProp.PlayerFoot + (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / this._Count) * Vector2.right) * 6.5f;
            if (!PathWalker.TryGetWalkable(want, 6f, out Vector2 foot)) foot = WorldProp.PlayerFoot;

            RunawayAnimal hen = RunawayAnimal.Create(LifeArt.Actor("ga_mai"), foot, 6.2f, 9f, false);
            this._Hens.Add(hen);
            this.Keep(hen.gameObject);
        }

        AudioManager.Play(SoundId.HEN);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        for (int i = this._Hens.Count - 1; i >= 0; i--)
        {
            if ((this._Hens[i].Foot - WorldProp.PlayerFoot).sqrMagnitude > 1f) continue;

            PuffFx.Play(this._Hens[i].Foot);
            AudioManager.Play(SoundId.HEN);
            Destroy(this._Hens[i].gameObject);
            this._Hens.RemoveAt(i);
            Objective.Notify();
        }

        if (this._Hens.Count == 0) this.Win();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        float best = float.MaxValue;
        foreach (RunawayAnimal hen in this._Hens)
        {
            float distance = (hen.Foot - WorldProp.PlayerFoot).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            position = hen.Foot;
        }

        return best < float.MaxValue;
    }
}
