using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaManager : Singleton<AreaManager>
{
    [SerializeField] protected LakeFishingManager _LakeFishingManager;

    public LakeFishingManager LakeFishingManager => _LakeFishingManager;

    [SerializeField] protected MarketAreaManager _MarketAreaManager;

    public MarketAreaManager MarketAreaManager => _MarketAreaManager;
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadLakeFishingManager();
        this.LoadMarketAreaManager();
    }

    protected virtual void LoadMarketAreaManager()
    {
        if (this._MarketAreaManager != null) return;

        this._MarketAreaManager = GetComponentInChildren<MarketAreaManager>();
    }

    protected virtual void LoadLakeFishingManager()
    {
        if (this._LakeFishingManager != null) return;

        this._LakeFishingManager = GetComponentInChildren<LakeFishingManager>();
    }
}
