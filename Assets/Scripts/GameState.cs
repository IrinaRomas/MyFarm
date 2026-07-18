// GameState.cs
//
// Engine-agnostic core game logic — no "using UnityEngine" here on purpose.
// This is a direct port of the balance/rules already tested in the HTML/JS
// prototype (farm_shop_prototype.html): same seed costs, grow times, factory
// recipes and sell prices. Attach it to Unity via GameManager.cs (separate file).
//
// Time is tracked as Unix milliseconds (GameState.NowMs()), exactly like the
// web version's Date.now(). That means crops/factories keep "growing" while
// the app is closed — reopening the app and calling TryHarvest/TryCollectFactory
// with a fresh NowMs() just works, no special offline-catch-up code needed.

using System;
using System.Collections.Generic;

[Serializable]
public class CropDef {
    public string id;
    public string displayName;
    public int seedCost;
    public double growMs;
    public int yieldAmount;
    public int sellPrice;
}

[Serializable]
public class RecipeDef {
    public string id;
    public string displayName;
    public string inputId;
    public int inputAmount;
    public string outputId;
    public int outputAmount;
    public double timeMs;
    public int unlockCost;
}

[Serializable]
public class Plot {
    public bool isEmpty = true;
    public string cropId;
    public double plantedAtMs;
}

[Serializable]
public class FactoryState {
    public bool unlocked;
    public bool isActive;
    public double startedAtMs;
}

[Serializable]
public class Inventory {
    public float wheat;
    public float carrot;
    public float milk;
    public float bread;
    public float cheese;

    public float Get(string key) {
        switch (key) {
            case "wheat": return wheat;
            case "carrot": return carrot;
            case "milk": return milk;
            case "bread": return bread;
            case "cheese": return cheese;
            default: return 0f;
        }
    }

    public void Add(string key, float amount) { Set(key, Get(key) + amount); }
    public void Subtract(string key, float amount) { Set(key, Get(key) - amount); }

    private void Set(string key, float value) {
        switch (key) {
            case "wheat": wheat = value; break;
            case "carrot": carrot = value; break;
            case "milk": milk = value; break;
            case "bread": bread = value; break;
            case "cheese": cheese = value; break;
        }
    }
}

// This is what actually gets JSON-serialized for save/load (see GameManager.cs).
[Serializable]
public class GameSaveData {
    public float coins = 40;
    public Inventory inventory = new Inventory();
    public List<Plot> plots = new List<Plot>();
    public int cows;
    public FactoryState bakery = new FactoryState();
    public FactoryState creamery = new FactoryState();
}

public class GameState {
    public const int MaxPlots = 9;
    public const float CowMilkPerSec = 0.15f;

    // Same numbers as CROPS in farm_shop_prototype.html
    public static readonly Dictionary<string, CropDef> Crops = new Dictionary<string, CropDef> {
        ["wheat"] = new CropDef { id = "wheat", displayName = "Пшеница", seedCost = 2, growMs = 12000, yieldAmount = 3, sellPrice = 1 },
        ["carrot"] = new CropDef { id = "carrot", displayName = "Морковь", seedCost = 5, growMs = 28000, yieldAmount = 2, sellPrice = 3 },
    };

    // Same numbers as RECIPES
    public static readonly Dictionary<string, RecipeDef> Recipes = new Dictionary<string, RecipeDef> {
        ["bakery"] = new RecipeDef { id = "bakery", displayName = "Пекарня", inputId = "wheat", inputAmount = 5, outputId = "bread", outputAmount = 2, timeMs = 20000, unlockCost = 30 },
        ["creamery"] = new RecipeDef { id = "creamery", displayName = "Сыроварня", inputId = "milk", inputAmount = 5, outputId = "cheese", outputAmount = 2, timeMs = 30000, unlockCost = 80 },
    };

    // Same numbers as SELL_PRICE
    public static readonly Dictionary<string, int> SellPrice = new Dictionary<string, int> {
        ["wheat"] = 1, ["carrot"] = 3, ["milk"] = 2, ["bread"] = 8, ["cheese"] = 15,
    };

    public GameSaveData Data { get; private set; }

    public GameState(GameSaveData loaded) {
        Data = loaded ?? CreateNewGame();
    }

    public static double NowMs() {
        return (double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public static GameSaveData CreateNewGame() {
        var data = new GameSaveData();
        data.plots = new List<Plot>();
        for (int i = 0; i < 4; i++) data.plots.Add(new Plot());
        return data;
    }

    public int CowCost() {
        return (int)Math.Ceiling(25 * Math.Pow(1.6, Data.cows));
    }

    public int PlotCost() {
        return (int)Math.Ceiling(20 * Math.Pow(1.7, Data.plots.Count - 4));
    }

    public bool TryPlant(int plotIndex, string cropId) {
        if (plotIndex < 0 || plotIndex >= Data.plots.Count) return false;
        Plot plot = Data.plots[plotIndex];
        if (!plot.isEmpty) return false;
        CropDef def;
        if (!Crops.TryGetValue(cropId, out def)) return false;
        if (Data.coins < def.seedCost) return false;

        Data.coins -= def.seedCost;
        plot.isEmpty = false;
        plot.cropId = cropId;
        plot.plantedAtMs = NowMs();
        return true;
    }

    public bool IsReadyToHarvest(int plotIndex, double nowMs) {
        if (plotIndex < 0 || plotIndex >= Data.plots.Count) return false;
        Plot plot = Data.plots[plotIndex];
        if (plot.isEmpty) return false;
        CropDef def = Crops[plot.cropId];
        return (nowMs - plot.plantedAtMs) >= def.growMs;
    }

    public bool TryHarvest(int plotIndex, double nowMs) {
        if (!IsReadyToHarvest(plotIndex, nowMs)) return false;
        Plot plot = Data.plots[plotIndex];
        CropDef def = Crops[plot.cropId];
        Data.inventory.Add(def.id, def.yieldAmount);
        plot.isEmpty = true;
        plot.cropId = null;
        return true;
    }

    public bool TryExpandPlot() {
        if (Data.plots.Count >= MaxPlots) return false;
        int cost = PlotCost();
        if (Data.coins < cost) return false;
        Data.coins -= cost;
        Data.plots.Add(new Plot());
        return true;
    }

    public bool TryBuyCow() {
        int cost = CowCost();
        if (Data.coins < cost) return false;
        Data.coins -= cost;
        Data.cows += 1;
        return true;
    }

    // Call this every frame (or every fixed tick) with elapsed real time in ms.
    public void TickPassiveIncome(double deltaMs) {
        if (Data.cows > 0) {
            Data.inventory.milk += Data.cows * CowMilkPerSec * (float)(deltaMs / 1000.0);
        }
    }

    private FactoryState GetFactory(string key) {
        if (key == "bakery") return Data.bakery;
        if (key == "creamery") return Data.creamery;
        return null;
    }

    public bool TryUnlockFactory(string key) {
        FactoryState f = GetFactory(key);
        RecipeDef r;
        if (f == null || f.unlocked || !Recipes.TryGetValue(key, out r)) return false;
        if (Data.coins < r.unlockCost) return false;
        Data.coins -= r.unlockCost;
        f.unlocked = true;
        return true;
    }

    public bool TryRunFactory(string key, double nowMs) {
        FactoryState f = GetFactory(key);
        RecipeDef r;
        if (f == null || !f.unlocked || f.isActive || !Recipes.TryGetValue(key, out r)) return false;
        if (Data.inventory.Get(r.inputId) < r.inputAmount) return false;
        Data.inventory.Subtract(r.inputId, r.inputAmount);
        f.isActive = true;
        f.startedAtMs = nowMs;
        return true;
    }

    public bool IsFactoryReadyToCollect(string key, double nowMs) {
        FactoryState f = GetFactory(key);
        RecipeDef r;
        if (f == null || !f.isActive || !Recipes.TryGetValue(key, out r)) return false;
        return (nowMs - f.startedAtMs) >= r.timeMs;
    }

    public bool TryCollectFactory(string key, double nowMs) {
        if (!IsFactoryReadyToCollect(key, nowMs)) return false;
        FactoryState f = GetFactory(key);
        RecipeDef r = Recipes[key];
        Data.inventory.Add(r.outputId, r.outputAmount);
        f.isActive = false;
        return true;
    }

    // Bundles all sellable goods into one sale, like the "Продать всё" shop
    // building in the web prototype.
    public int SellAll() {
        int earned = 0;
        foreach (KeyValuePair<string, int> kv in SellPrice) {
            int qty = (int)Math.Floor(Data.inventory.Get(kv.Key));
            if (qty > 0) {
                earned += qty * kv.Value;
                Data.inventory.Subtract(kv.Key, qty);
            }
        }
        Data.coins += earned;
        return earned;
    }
}
