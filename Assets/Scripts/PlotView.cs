// PlotView.cs
//
// World-space view for a single farm plot. Purely a renderer + click target —
// all rules (cost, grow time, ready state) live in GameState; this just reads
// GameManager.Instance.State and draws it.

using UnityEngine;

public class PlotView : MonoBehaviour, IIsoClickable {
    private static readonly Color SoilEmpty = new Color(0.55f, 0.42f, 0.28f);
    private static readonly Color SoilOutline = new Color(0.35f, 0.25f, 0.15f);
    private static readonly Color WheatColor = new Color(0.85f, 0.72f, 0.15f);
    private static readonly Color CarrotColor = new Color(0.9f, 0.5f, 0.1f);
    private static readonly Color ReadyOutline = new Color(0.3f, 1f, 0.4f);

    public int PlotIndex { get; private set; }

    private SpriteRenderer soilRenderer;
    private SpriteRenderer cropRenderer;
    private TextMesh label;

    public void Init(int plotIndex, Vector2 center) {
        PlotIndex = plotIndex;
        transform.localPosition = center;

        soilRenderer = CreateChildSprite("Soil", 0);
        soilRenderer.sprite = IsoSpriteFactory.Diamond(SoilEmpty, SoilOutline);

        cropRenderer = CreateChildSprite("Crop", 1);
        cropRenderer.transform.localScale = Vector3.zero;

        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(IsoGridUtil.TileW * 0.9f, IsoGridUtil.TileH * 0.9f);
        col.isTrigger = true;

        label = CreateLabel();

        Refresh();
    }

    private SpriteRenderer CreateChildSprite(string name, int order) {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        return sr;
    }

    private TextMesh CreateLabel() {
        var go = new GameObject("Label");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.32f, -1f);
        var tm = go.AddComponent<TextMesh>();
        tm.characterSize = 0.06f;
        tm.fontSize = 44;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        return tm;
    }

    public void Refresh() {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        Plot plot = gm.State.Data.plots[PlotIndex];

        if (plot.isEmpty) {
            cropRenderer.transform.localScale = Vector3.zero;
            label.text = "";
            return;
        }

        CropDef def = GameState.Crops[plot.cropId];
        double now = GameState.NowMs();
        float progress = Mathf.Clamp01((float)((now - plot.plantedAtMs) / def.growMs));
        bool ready = progress >= 1f;

        Color cropColor = plot.cropId == "wheat" ? WheatColor : CarrotColor;
        cropRenderer.sprite = IsoSpriteFactory.Diamond(cropColor, ready ? ReadyOutline : SoilOutline);
        cropRenderer.transform.localScale = Vector3.one * (0.35f + 0.55f * progress);

        int secondsLeft = Mathf.CeilToInt((1f - progress) * (float)(def.growMs / 1000.0));
        label.text = ready ? "Собрать!" : secondsLeft + "с";
    }

    public void OnIsoClick() {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        Plot plot = gm.State.Data.plots[PlotIndex];

        if (plot.isEmpty) {
            if (FarmHud.SelectedSeed == "carrot") gm.OnPlantCarrot(PlotIndex);
            else gm.OnPlantWheat(PlotIndex);
        } else if (gm.State.IsReadyToHarvest(PlotIndex, GameState.NowMs())) {
            gm.OnHarvest(PlotIndex);
        }
    }
}
