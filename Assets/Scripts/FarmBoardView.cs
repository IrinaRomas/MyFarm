// FarmBoardView.cs
//
// Owns every PlotView/BuildingView instance and keeps them in sync with
// GameManager.OnStateChanged. New plot GameObjects are created lazily as
// GameState.Data.plots grows (see GameState.TryExpandPlot).

using System.Collections.Generic;
using UnityEngine;

public class FarmBoardView : MonoBehaviour {
    private readonly Dictionary<int, PlotView> plotViews = new Dictionary<int, PlotView>();
    private readonly List<BuildingView> buildingViews = new List<BuildingView>();

    public void Build() {
        GameManager gm = GameManager.Instance;
        gm.OnStateChanged += HandleStateChanged;

        AddBuilding(BuildingView.Kind.Pasture, IsoGridUtil.PastureCenter());
        AddBuilding(BuildingView.Kind.Bakery, IsoGridUtil.BakeryCenter());
        AddBuilding(BuildingView.Kind.Creamery, IsoGridUtil.CreameryCenter());
        AddBuilding(BuildingView.Kind.Shop, IsoGridUtil.ShopCenter());

        SyncPlots();
    }

    private void AddBuilding(BuildingView.Kind kind, Vector2 center) {
        var go = new GameObject(kind + "View");
        go.transform.SetParent(transform, false);
        var view = go.AddComponent<BuildingView>();
        view.Init(kind, center);
        buildingViews.Add(view);
    }

    private void HandleStateChanged() {
        SyncPlots();
        for (int i = 0; i < buildingViews.Count; i++) buildingViews[i].Refresh();
        foreach (KeyValuePair<int, PlotView> kv in plotViews) kv.Value.Refresh();
    }

    private void SyncPlots() {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        int count = gm.State.Data.plots.Count;
        for (int i = 0; i < count; i++) {
            if (plotViews.ContainsKey(i)) continue;
            var go = new GameObject("Plot" + i);
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<PlotView>();
            view.Init(i, IsoGridUtil.CenterForPlotIndex(i));
            plotViews[i] = view;
        }
    }

    private void OnDestroy() {
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.OnStateChanged -= HandleStateChanged;
    }
}
