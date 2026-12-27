using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonSelectFishingManager : ButtonSelectItemManager
{
    [SerializeField]
    private bool _lastInto = false;
    [SerializeField]
    private bool _lastAuto = false;

    [Header("Landscape (để trống nếu không dùng)")]
    [SerializeField]
    private TMPro.TMP_Text _Text_Label;      // "Câu cá" khi chưa câu, "Thu cần" khi đang câu

    private bool _lastCatching = false;

    protected override void ResetValue()
    {
        base.ResetValue();

        UpdateFishingObjects(false);
        UpdateLight(false);
    }
    private void Update()
    {
        RefreshState();
    }

    public void RefreshState()
    {
        bool into = AreaManager.Instance.LakeFishingManager.CheckPlayerInPlotFishingArea();
        bool auto = AreaManager.Instance.LakeFishingManager.IsAutoFishing;

        // Chỉ cập nhật khi trạng thái thay đổi.
        if (into != _lastInto || auto != _lastAuto)
        {
            // Bản mới: đang câu thì nút Giật thế chỗ nút này (UIFishingGame)
            bool isGame = AreaManager.Instance.LakeFishingManager.IsGame;
            UpdateFishingObjects(into && !(isGame && auto));
            UpdateLight(auto && !isGame);

            _lastInto = into;
            _lastAuto = auto;
        }

        UpdateLabel(auto);
        UpdateVibration();
    }

    private void UpdateLabel(bool auto)
    {
        if (this._Text_Label == null) return;

        string label = LanguageManager.Get(auto ? "hud.fish.stop" : "hud.fish.start");

        if (this._Text_Label.text != label) this._Text_Label.text = label;
    }

    // Cá cắn câu thì rung máy một nhịp (nếu người chơi bật Rung trong Cài đặt)
    private void UpdateVibration()
    {
        if (this._Text_Label == null) return;

        bool catching = AreaManager.Instance.LakeFishingManager.IsCatching;

        if (catching && !_lastCatching) GameSettings.Vibrate();

        _lastCatching = catching;
    }

    private void UpdateFishingObjects(bool into)
    {
        foreach (Transform obj in this.transform)
        {
            if (obj == null) continue;

            obj.gameObject.SetActive(into);
        }
    }

    private void UpdateLight(bool auto)
    {
        if (this._Image_Light == null) return;

        this._Image_Light.SetActive(auto);
    }
}
