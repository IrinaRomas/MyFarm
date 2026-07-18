// FarmBootstrap.cs
//
// Builds the whole playable scene from code the moment Play starts — no
// manual Editor wiring required. Drop into any scene with a Main Camera and
// press Play: GameManager, the isometric board, click routing and the HUD
// all get created automatically.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public static class FarmBootstrap {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init() {
        if (Object.FindFirstObjectByType<FarmBoardView>() != null) return;

        EnsureGameManager();
        EnsureEventSystem();
        SetupCamera();

        var boardGo = new GameObject("IsoBoard");
        boardGo.AddComponent<FarmBoardView>().Build();

        new GameObject("IsoClickRouter").AddComponent<IsoClickRouter>();
        new GameObject("FarmHud").AddComponent<FarmHud>();
    }

    private static void EnsureGameManager() {
        if (GameManager.Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    private static void EnsureEventSystem() {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }

    private static void SetupCamera() {
        Camera cam = Camera.main;
        if (cam == null) return;
        cam.orthographic = true;
        cam.orthographicSize = 3.3f;
        cam.transform.position = new Vector3(0.5f, -1.5f, -10f);
        cam.backgroundColor = new Color(0.53f, 0.75f, 0.45f);
    }
}
