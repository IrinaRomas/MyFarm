// BuildingView.cs
//
// World-space view for the pasture/bakery/creamery/shop tiles. Clicking a
// building advances it to its next sensible action: unlock -> run -> collect
// (pasture just buys a cow each click, shop just sells everything).

using UnityEngine;

public class BuildingView : MonoBehaviour, IIsoClickable {
    public enum Kind { Pasture, Bakery, Creamery, Shop }

    private static readonly Color BaseFill = new Color(0.55f, 0.55f, 0.6f);
    private static readonly Color BaseOutline = new Color(0.25f, 0.25f, 0.3f);
    private static readonly Color ActiveOutline = new Color(0.3f, 1f, 0.4f);
    private static readonly Color LockedFill = new Color(0.3f, 0.3f, 0.32f);

    public Kind BuildingKind { get; private set; }

    private SpriteRenderer bodyRenderer;
    private TextMesh titleLabel;
    private TextMesh statusLabel;

    public void Init(Kind kind, Vector2 center) {
        BuildingKind = kind;
        transform.localPosition = center;

        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(transform, false);
        bodyRenderer = bodyGo.AddComponent<SpriteRenderer>();
        bodyRenderer.sortingOrder = 1;

        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.3f, 1.3f);
        col.isTrigger = true;

        titleLabel = CreateLabel("Title", 0.55f, 38);
        statusLabel = CreateLabel("Status", -0.55f, 32);
        titleLabel.text = TitleFor(kind);

        Refresh();
    }

    private TextMesh CreateLabel(string name, float yOffset, int fontSize) {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, yOffset, -1f);
        var tm = go.AddComponent<TextMesh>();
        tm.characterSize = 0.06f;
        tm.fontSize = fontSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        return tm;
    }

    private static string TitleFor(Kind kind) {
        switch (kind) {
            case Kind.Pasture: return "Пастбище";
            case Kind.Bakery: return "Пекарня";
            case Kind.Creamery: return "Сыроварня";
            default: return "Магазин";
        }
    }

    public void Refresh() {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        GameSaveData d = gm.State.Data;
        double now = GameState.NowMs();

        if (BuildingKind == Kind.Pasture) {
            bodyRenderer.sprite = IsoSpriteFactory.RoundedSquare(BaseFill, BaseOutline);
            statusLabel.text = d.cows + " коров | +" + gm.State.CowCost();
            return;
        }
        if (BuildingKind == Kind.Shop) {
            bodyRenderer.sprite = IsoSpriteFactory.RoundedSquare(BaseFill, BaseOutline);
            statusLabel.text = "Продать всё";
            return;
        }

        string key = BuildingKind == Kind.Bakery ? "bakery" : "creamery";
        FactoryState f = key == "bakery" ? d.bakery : d.creamery;
        RecipeDef r = GameState.Recipes[key];

        if (!f.unlocked) {
            bodyRenderer.sprite = IsoSpriteFactory.RoundedSquare(LockedFill, BaseOutline);
            statusLabel.text = "Открыть: " + r.unlockCost;
        } else if (f.isActive) {
            bool ready = gm.State.IsFactoryReadyToCollect(key, now);
            bodyRenderer.sprite = IsoSpriteFactory.RoundedSquare(BaseFill, ready ? ActiveOutline : BaseOutline);
            statusLabel.text = ready ? "Готово!" : "Варится...";
        } else {
            bodyRenderer.sprite = IsoSpriteFactory.RoundedSquare(BaseFill, BaseOutline);
            statusLabel.text = r.inputAmount + " " + r.inputId + " -> " + r.outputAmount + " " + r.outputId;
        }
    }

    public void OnIsoClick() {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        double now = GameState.NowMs();

        if (BuildingKind == Kind.Pasture) { gm.OnBuyCow(); return; }
        if (BuildingKind == Kind.Shop) { gm.OnSellAll(); return; }

        string key = BuildingKind == Kind.Bakery ? "bakery" : "creamery";
        FactoryState f = key == "bakery" ? gm.State.Data.bakery : gm.State.Data.creamery;

        if (!f.unlocked) gm.OnUnlockFactory(key);
        else if (!f.isActive) gm.OnRunFactory(key);
        else if (gm.State.IsFactoryReadyToCollect(key, now)) gm.OnCollectFactory(key);
    }
}
