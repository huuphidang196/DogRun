using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class FarmingPlantManager : Singleton<FarmingPlantManager>
{
    [SerializeField] protected List<CropDefinitionSO> _List_CropSO = new();
    public CropDefinitionSO CropSO_Needed(CropType cropType) => this._List_CropSO.Find(x => x.CropType == cropType);

    [SerializeField] protected List<PlotData> _Plots;
    public List<PlotData> Plots => this._Plots;

    /// <summary>Trồng lại đúng cây, đúng độ lớn khi nạp game đã lưu.</summary>
    public virtual void RestorePlot(Vector3Int origin, PlotState state, CropType cropType, GrowthStage stage, float timer)
    {
        PlotData plot = this._Plots.Find(x => x.Origin == origin);
        CropDefinitionSO crop = this.CropSO_Needed(cropType);

        if (plot == null || crop == null) return;

        plot.State = state;
        plot.CropSO = crop;
        plot.GrowthStage = stage;
        plot.GrowTimer = timer;

        this.GroundPlant.Plant(plot.Origin, plot.CropSO, plot.GrowthStage);
    }
    private const int Count_Plot = 2;

    [SerializeField] protected GroundPlant _GroundPlant;
    public GroundPlant GroundPlant => this._GroundPlant;

    [SerializeField] protected PlotHightLightPlant _PlotHightLightPlant;

    [SerializeField] protected PolygonCollider2D m_FarmArea;

    [SerializeField] protected float m_HighlightDistance = 2.8f;

    [SerializeField] protected PlotData _CurrentPlot;
    public PlotData CurrentPlotData => this._CurrentPlot;

    [SerializeField] protected bool allowedChangeState = false;
    public bool AllowChangeState => this.allowedChangeState;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadAllCropDefinitionSO();
        this.LoadFarmAreaCollider2D();
        this.LoadGroundPlant();
        this.LoadPlotHightLightPlant();
        this.LoadPlotsInitilize();
    }

    protected virtual void LoadPlotHightLightPlant()
    {
        if (this._PlotHightLightPlant != null) return;

        this._PlotHightLightPlant = GetComponentInChildren<PlotHightLightPlant>();

        this._PlotHightLightPlant.gameObject.SetActive(false);
    }

    protected virtual void LoadFarmAreaCollider2D()
    {
        if (this.m_FarmArea != null) return;

        this.m_FarmArea = GetComponent<PolygonCollider2D>();
    }

    protected virtual void LoadPlotsInitilize()
    {
        if (this._Plots.Count > 0) return;

        for (int i = 0; i < Count_Plot; i++)
        {
            for (int j = 0; j < Count_Plot; j++)
            {
                PlotData plot = new PlotData();
                plot.Origin = new Vector3Int(-90 + 6 * i, 52 + 6 * j, 0);
                plot.State = PlotState.Empty;
                plot.CropSO = null;
                plot.GrowthStage = 0;

                this._Plots.Add(plot);
            }
        }
    }

    protected virtual void LoadGroundPlant()
    {
        if (this._GroundPlant != null) return;

        this._GroundPlant = GetComponent<GroundPlant>();
    }

    protected virtual void LoadAllCropDefinitionSO()
    {
        if (this._List_CropSO.Count > 0) return;

        _List_CropSO.Clear();

        CropDefinitionSO[] cropSOs =
            Resources.LoadAll<CropDefinitionSO>("SO/Tilemap");

        _List_CropSO.AddRange(cropSOs);
    }

    protected virtual void Update()
    {
        this.ConsiderAllowChangeState();

        this.UpdateCropGrowth();

        this.CheckPlayerPlotWantChangeState();

        if (this._PlotHightLightPlant.gameObject.activeInHierarchy == (_CurrentPlot != null)) return;

        this._PlotHightLightPlant.gameObject.SetActive(_CurrentPlot != null);

    }

    protected virtual void ConsiderAllowChangeState()
    {
        this.allowedChangeState = false;

        if (this._CurrentPlot != null)
        {
            bool isGrowing =
                this._CurrentPlot.State == PlotState.Growing &&
                this._CurrentPlot.GrowthStage != GrowthStage.Mature;

            bool isEmptyWithoutSeed =
                this._CurrentPlot.State == PlotState.Empty &&
                !PlayerCtrl.Instance.PlayerInventory.HasPlantableItem();

            this.allowedChangeState = !isGrowing && !isEmptyWithoutSeed;
        }
    }

    private void UpdateCropGrowth()
    {
        foreach (PlotData plot in _Plots)
        {
            if (plot.State != PlotState.Growing)
                continue;

            // Ô đang lớn mà không có cây (dữ liệu hỏng): trả về đất trống, tránh kẹt vĩnh viễn
            if (plot.CropSO == null)
            {
                plot.State = PlotState.Empty;
                plot.GrowthStage = GrowthStage.Seed;
                plot.GrowTimer = 0f;
                this.GroundPlant.ClearPlot(plot.Origin);
                continue;
            }

            if (plot.GrowthStage == GrowthStage.Mature)
                continue;

            plot.GrowTimer += Time.deltaTime;

            if (plot.GrowTimer >= plot.CropSO.GrowTime)
            {
                plot.GrowTimer = 0f;

                if (plot.GrowthStage == GrowthStage.Seed)
                {
                    plot.GrowthStage = GrowthStage.Growing;
                }
                else if (plot.GrowthStage == GrowthStage.Growing)
                {
                    plot.GrowthStage = GrowthStage.Mature;
                    plot.State = PlotState.Harvestable;
                }
                // if (currentPlot.CropSO == null) currentPlot.CropSO = 
                this.GroundPlant.Plant(plot.Origin, plot.CropSO, plot.GrowthStage);
            }
        }
    }

    /// <summary>Có ô nào đang lớn không.</summary>
    public virtual bool HasGrowingPlot() => this._Plots.Exists(x => x.State == PlotState.Growing && x.CropSO != null);

    /// <summary>Mọi cây đang lớn chín ngay (xem quảng cáo ở ruộng).</summary>
    public virtual void RipenAll()
    {
        foreach (PlotData plot in this._Plots)
        {
            if (plot.State != PlotState.Growing || plot.CropSO == null) continue;

            plot.GrowTimer = 0f;
            plot.GrowthStage = GrowthStage.Mature;
            plot.State = PlotState.Harvestable;
            this.GroundPlant.Plant(plot.Origin, plot.CropSO, plot.GrowthStage);
        }
    }

    /// <summary>
    /// Một điểm bất kỳ có nằm trong khu ruộng không (dùng cho Player và điểm đến của chó).
    /// </summary>
    public virtual bool CheckInsideFarmArea(Vector2 position)
    {
        return this.m_FarmArea != null && this.m_FarmArea.OverlapPoint(position);
    }

    /// <summary>
    /// Ở trong khu ruộng, hoặc cách mép ruộng không quá distance.
    /// </summary>
    public virtual bool CheckNearFarmArea(Vector2 position, float distance)
    {
        return this.m_FarmArea != null &&
               (this.m_FarmArea.ClosestPoint(position) - position).sqrMagnitude <= distance * distance;
    }

    public virtual bool CheckPlayerInPlot() => this.CheckInsideFarmArea(PlayerCtrl.Instance.transform.position);
    public virtual void CheckPlayerPlotWantChangeState()
    {
        Vector2 playerPos = PlayerCtrl.Instance.transform.position;

        // Không nằm trong khu vực ruộng
        if (!m_FarmArea.OverlapPoint(playerPos))
        {
            if (_CurrentPlot != null)
            {
                _CurrentPlot = null;
            }

            return;
        }

        // Tìm plot gần nhất
        PlotData nearestPlot = null;
        float minDistance = float.MaxValue;

        foreach (PlotData plot in _Plots)
        {
            Vector2 plotCenter = (Vector2Int)plot.Origin + new Vector2(1.5f, 1.5f);

            float distance = Vector2.Distance(playerPos, plotCenter);

            if (distance <= m_HighlightDistance && distance < minDistance && distance >= 2f)
            {
                minDistance = distance;
                nearestPlot = plot;
            }
        }

        // Không có plot gần
        if (nearestPlot == null)
        {
            _CurrentPlot = null;
            return;
        }

        // Vẫn ở plot cũ
        if (_CurrentPlot == nearestPlot)
            return;

        _CurrentPlot = nearestPlot;
    }


}


