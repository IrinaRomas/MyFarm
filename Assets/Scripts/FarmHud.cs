// FarmHud.cs
//
// Screen-space Canvas UI: coins/inventory readout, a seed-selection toolbar
// (click a plot to plant whichever seed is selected here) and the
// expand-plot / sell-all buttons. Replaces DebugHud's OnGUI panel.

using UnityEngine;
using UnityEngine.UI;

public class FarmHud : MonoBehaviour {
    private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color IdleColor = new Color(1f, 1f, 1f, 0.15f);
    private static readonly Color SelectedColor = new Color(1f, 0.85f, 0.2f, 0.6f);

    public static string SelectedSeed = "wheat";

    private Text coinsText;
    private Text inventoryText;
    private Text expandLabel;
    private Button expandButton;
    private Image wheatHighlight;
    private Image carrotHighlight;

    private void Awake() {
        BuildUi();
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.OnStateChanged += Refresh;
        Refresh();
    }

    private void OnDestroy() {
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.OnStateChanged -= Refresh;
    }

    private void Refresh() {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        GameSaveData d = gm.State.Data;

        coinsText.text = "Монеты: " + d.coins.ToString("F0");
        inventoryText.text =
            "Пшеница " + d.inventory.wheat.ToString("F0") +
            "   Морковь " + d.inventory.carrot.ToString("F0") +
            "   Молоко " + d.inventory.milk.ToString("F1") +
            "   Хлеб " + d.inventory.bread.ToString("F0") +
            "   Сыр " + d.inventory.cheese.ToString("F0");

        bool canExpand = d.plots.Count < GameState.MaxPlots;
        expandButton.interactable = canExpand;
        expandLabel.text = canExpand ? "Расширить (" + gm.State.PlotCost() + ")" : "Все грядки открыты";

        wheatHighlight.color = SelectedSeed == "wheat" ? SelectedColor : IdleColor;
        carrotHighlight.color = SelectedSeed == "carrot" ? SelectedColor : IdleColor;
    }

    private void BuildUi() {
        var canvasGo = new GameObject("Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        canvasGo.AddComponent<GraphicRaycaster>();

        // Top bar: coins + inventory readout.
        RectTransform topBar = CreatePanel(canvasGo.transform, "TopBar",
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -70), Vector2.zero);

        coinsText = CreateText(topBar, "CoinsText", 28, TextAnchor.MiddleLeft);
        Anchor(coinsText.rectTransform, new Vector2(0, 0), new Vector2(0.32f, 1), new Vector2(20, 0), new Vector2(0, 0));

        inventoryText = CreateText(topBar, "InventoryText", 18, TextAnchor.MiddleRight);
        Anchor(inventoryText.rectTransform, new Vector2(0.32f, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-20, 0));

        // Bottom-left: seed selection toolbar.
        RectTransform seedBar = CreatePanel(canvasGo.transform, "SeedBar",
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(340, 80));

        Button wheatBtn = CreateButton(seedBar, "WheatButton", "Пшеница", out wheatHighlight);
        Anchor(wheatBtn.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0.48f, 1), new Vector2(4, 4), new Vector2(-4, -4));
        wheatBtn.onClick.AddListener(() => SelectedSeed = "wheat");

        Button carrotBtn = CreateButton(seedBar, "CarrotButton", "Морковь", out carrotHighlight);
        Anchor(carrotBtn.GetComponent<RectTransform>(), new Vector2(0.52f, 0), new Vector2(1, 1), new Vector2(4, 4), new Vector2(-4, -4));
        carrotBtn.onClick.AddListener(() => SelectedSeed = "carrot");

        // Bottom-right: expand plot / sell all.
        RectTransform actionBar = CreatePanel(canvasGo.transform, "ActionBar",
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(-360, 20), new Vector2(-20, 80));

        Image expandHighlight;
        expandButton = CreateButton(actionBar, "ExpandButton", "Расширить", out expandHighlight);
        Anchor(expandButton.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0.58f, 1), new Vector2(4, 4), new Vector2(-4, -4));
        expandLabel = expandButton.GetComponentInChildren<Text>();
        expandButton.onClick.AddListener(() => GameManager.Instance.OnExpandPlot());

        Image sellHighlight;
        Button sellButton = CreateButton(actionBar, "SellButton", "Продать всё", out sellHighlight);
        Anchor(sellButton.GetComponent<RectTransform>(), new Vector2(0.62f, 0), new Vector2(1, 1), new Vector2(4, 4), new Vector2(-4, -4));
        sellButton.onClick.AddListener(() => GameManager.Instance.OnSellAll());
    }

    private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        Anchor(rt, anchorMin, anchorMax, offsetMin, offsetMax);
        var img = go.AddComponent<Image>();
        img.color = PanelColor;
        return rt;
    }

    private static Text CreateText(RectTransform parent, string name, int fontSize, TextAnchor alignment) {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        return text;
    }

    private static Button CreateButton(RectTransform parent, string name, string label, out Image highlight) {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        highlight = go.AddComponent<Image>();
        highlight.color = IdleColor;
        var button = go.AddComponent<Button>();

        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var text = textGo.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        Anchor(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        return button;
    }

    private static void Anchor(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }
}
