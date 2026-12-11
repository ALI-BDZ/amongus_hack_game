using HarmonyLib;
using ImposterPeek.Features;
using UnityEngine;

namespace ImposterPeek.Patches;

/// <summary>
/// Among Us converts the mouse into world space with Camera.main and hit-tests
/// the HUD colliders against that point. While the gameplay camera is zoomed,
/// the HUD is still rendered by HudManager.UICamera at its normal scale, so the
/// click map no longer matches the visual map. This postfix recomputes the
/// controller's world positions from its raw screen positions using the UI
/// camera, restoring correct clicks at any zoom level.
/// </summary>
public static class InputPatches
{
    // Postfix for Controller.Update().
    public static void AfterControllerUpdate(Controller __instance)
    {
        if (!CameraZoomFeature.Instance.IsZoomed) return;

        var hud = HudManager.Instance;
        var uiCamera = hud != null ? hud.UICamera : null;
        if (uiCamera == null) return;

        var touches = __instance.Touches;
        if (touches == null) return;

        for (int i = 0; i < touches.Length; i++)
        {
            var touch = touches[i];
            if (touch == null) continue;

            // Touch 0 is the mouse on desktop; Input.mousePosition is always in
            // pixels, so we don't depend on how the game stored its screen pos.
            Vector2 screen = i == 0 ? (Vector2)Input.mousePosition : touch.ScreenPosition;

            touch.Position = ToWorld(uiCamera, screen);

            // Fix the drag-start point once, at press time, and whenever the game
            // provides a real down screen position; never track the live cursor.
            if (touch.TouchStart)
            {
                Vector2 down = touch.ScreenDownAt;
                if (down == Vector2.zero) down = screen;
                touch.DownAt = ToWorld(uiCamera, down);
            }
            else if (touch.ScreenDownAt != Vector2.zero)
            {
                touch.DownAt = ToWorld(uiCamera, touch.ScreenDownAt);
            }
        }
    }

    static Vector2 ToWorld(Camera camera, Vector2 screenPosition)
    {
        return camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 0f));
    }

    // Postfix for PassiveButtonManager.GetTouch(bool). This is the point the HUD
    // hit-tester uses, so it must also be expressed in UI-camera world space.
    public static void AfterGetTouch(bool getDownTouch, ref Vector2 __result)
    {
        if (!CameraZoomFeature.Instance.IsZoomed) return;

        var hud = HudManager.Instance;
        var uiCamera = hud != null ? hud.UICamera : null;
        if (uiCamera == null) return;

        Vector2 screen = Input.mousePosition;

        var manager = PassiveButtonManager.Instance;
        var controller = manager != null ? manager.controller : null;
        if (controller != null)
        {
            var touch = controller.GetTouch(0);
            if (touch != null && getDownTouch && touch.ScreenDownAt != Vector2.zero)
                screen = touch.ScreenDownAt;
        }

        __result = ToWorld(uiCamera, screen);
    }
}
