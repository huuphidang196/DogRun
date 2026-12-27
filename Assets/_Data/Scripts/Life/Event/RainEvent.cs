using System.Collections.Generic;
using UnityEngine;

/// <summary>Mưa rào: gom các bao thóc đang phơi trước khi ướt hết.</summary>
public class RainEvent : SurpriseEvent
{
    [SerializeField] protected List<Vector2> _Yards = new List<Vector2>();
    [SerializeField] protected int _Count = 8;
    [SerializeField] protected Sprite _RiceSprite;
    [SerializeField] protected RainView _Rain;

    private readonly List<WorldItem> _Bags = new List<WorldItem>();

    public override string GetText() => base.GetText() + "   " + (this._Count - this._Bags.Count) + "/" + this._Count;
    public override bool CanStart() => this.GetYard(out Vector2 _);

    // Sân phơi gần nhất, xa quá thì thôi không mưa
    protected virtual bool GetYard(out Vector2 yard)
    {
        yard = Vector2.zero;
        float best = 48f;
        foreach (Vector2 point in this._Yards)
        {
            float distance = Vector2.Distance(point, WorldProp.PlayerPosition);
            if (distance >= best) continue;
            best = distance;
            yard = point;
        }

        return best < 48f;
    }

    public override void Begin()
    {
        base.Begin();
        this._Bags.Clear();
        if (!this.GetYard(out Vector2 yard)) { this.IsOver = true; return; }

        this._Left += Vector2.Distance(yard, WorldProp.PlayerPosition) / 7f;
        for (int i = 0; i < this._Count; i++)
        {
            Vector2 want = yard + new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f) * .6f) * (1.6f + i * .75f) + Vector2.down * WorldProp.PLAYER_FEET;
            WorldItem bag = WorldItem.Create(this._RiceSprite, PathWalker.TryGetWalkable(want, 4f, out Vector2 foot) ? foot : yard, .95f, false);
            this._Bags.Add(bag);
            this.Keep(bag.gameObject);
        }

        if (this._Rain != null) this._Rain.Play(this._Left + 4f);
        AudioManager.Play(SoundId.THUNDER);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        for (int i = this._Bags.Count - 1; i >= 0; i--)
        {
            if ((this._Bags[i].Foot - WorldProp.PlayerFoot).sqrMagnitude > 1.9f) continue;
            this._Bags[i].Take();
            this._Bags.RemoveAt(i);
            Objective.Notify();
        }

        if (this._Bags.Count == 0) this.Win();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        float best = float.MaxValue;
        foreach (WorldItem bag in this._Bags)
        {
            float distance = (bag.Foot - WorldProp.PlayerFoot).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            position = bag.Foot + Vector2.up * WorldProp.PLAYER_FEET;
        }

        return best < float.MaxValue;
    }
}
