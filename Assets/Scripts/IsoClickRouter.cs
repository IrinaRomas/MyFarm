// IsoClickRouter.cs
//
// Routes left-clicks/taps on world-space tiles to whichever IIsoClickable
// sits on the clicked collider. Written against UnityEngine.InputSystem
// (not the legacy Input class) because this project's Active Input Handling
// is set to "Input System Package (New)" only.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public interface IIsoClickable {
    void OnIsoClick();
}

public class IsoClickRouter : MonoBehaviour {
    private void Update() {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (Camera.main == null) return;

        Vector2 screenPos = mouse.position.ReadValue();
        Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));

        Collider2D hit = Physics2D.OverlapPoint(world);
        if (hit == null) return;

        IIsoClickable clickable = hit.GetComponentInParent<IIsoClickable>();
        if (clickable != null) clickable.OnIsoClick();
    }
}
