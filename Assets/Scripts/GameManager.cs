// GameManager.cs
//
// Thin Unity wrapper around GameState. Put this on a single persistent
// GameObject in your scene (e.g. an empty "GameManager" object).
//
// Wiring it up in the Editor:
//   1. UI Buttons for planting: for each empty-plot prefab, add an OnClick()
//      entry pointing at GameManager.OnPlantWheat / OnPlantCarrot, passing
//      that plot's index as the int argument.
//   2. Harvest: make the crop icon on a ready plot clickable (Button or
//      EventTrigger -> PointerClick) calling OnHarvest(plotIndex).
//   3. Pasture/Bakery/Creamery/Shop buttons call OnBuyCow / OnUnlockFactory("bakery")
//      / OnRunFactory("bakery") / OnCollectFactory("bakery") / OnSellAll.
//   4. Subscribe to OnStateChanged from your UI-refresh script to redraw
//      coins/inventory/plot text after every action (mirrors renderAll() in
//      the web prototype).
//
// This script deliberately does NOT touch UI Text/Image directly — keep a
// separate "FarmView" script that reads GameManager.Instance.State.Data and
// updates the scene, the same separation the HTML version has between game
// state and render functions.

using UnityEngine;

public class GameManager : MonoBehaviour {
    private const string SaveKey = "farmShopSave_v1";

    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; }

    public event System.Action OnStateChanged;

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        State = new GameState(LoadData());
    }

    private void Update() {
        State.TickPassiveIncome(Time.deltaTime * 1000.0);
        if (OnStateChanged != null) OnStateChanged.Invoke();
    }

    private void OnApplicationPause(bool pauseStatus) {
        if (pauseStatus) Save();
    }

    private void OnApplicationQuit() {
        Save();
    }

    public void Save() {
        string json = JsonUtility.ToJson(State.Data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    private GameSaveData LoadData() {
        if (!PlayerPrefs.HasKey(SaveKey)) return null;
        string json = PlayerPrefs.GetString(SaveKey);
        try {
            return JsonUtility.FromJson<GameSaveData>(json);
        } catch {
            Debug.LogWarning("Save data was corrupt, starting a new game.");
            return null;
        }
    }

    // --- Hook these up to UI Button OnClick() events in the Inspector ---

    public void OnPlantWheat(int plotIndex) {
        if (State.TryPlant(plotIndex, "wheat")) { Save(); NotifyChanged(); }
    }

    public void OnPlantCarrot(int plotIndex) {
        if (State.TryPlant(plotIndex, "carrot")) { Save(); NotifyChanged(); }
    }

    public void OnHarvest(int plotIndex) {
        if (State.TryHarvest(plotIndex, GameState.NowMs())) { Save(); NotifyChanged(); }
    }

    public void OnExpandPlot() {
        if (State.TryExpandPlot()) { Save(); NotifyChanged(); }
    }

    public void OnBuyCow() {
        if (State.TryBuyCow()) { Save(); NotifyChanged(); }
    }

    public void OnUnlockFactory(string key) {
        if (State.TryUnlockFactory(key)) { Save(); NotifyChanged(); }
    }

    public void OnRunFactory(string key) {
        if (State.TryRunFactory(key, GameState.NowMs())) { Save(); NotifyChanged(); }
    }

    public void OnCollectFactory(string key) {
        if (State.TryCollectFactory(key, GameState.NowMs())) { Save(); NotifyChanged(); }
    }

    public void OnSellAll() {
        int earned = State.SellAll();
        if (earned > 0) { Save(); NotifyChanged(); }
    }

    private void NotifyChanged() {
        if (OnStateChanged != null) OnStateChanged.Invoke();
    }
}
