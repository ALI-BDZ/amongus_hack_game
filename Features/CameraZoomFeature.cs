using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImposterPeek.Features;

/// <summary>
/// Widens only the gameplay camera so most or all of the map is visible.
///
/// HudManager.UICamera is deliberately left untouched: Among Us draws the HUD
/// (kill button, joystick, task bar, end screens) through it at a fixed scale,
/// so changing it shrinks every UI element. Zooming only the world camera keeps
/// the HUD exactly as the game designed it.
///
/// HudManager.ShadowQuad is the world-sized darkness quad. It only covers the
/// normal view, so when zoomed out it appears as a grey/black square in the
/// middle of the screen. It is hidden while zoomed and restored afterwards.
/// </summary>
public sealed class CameraZoomFeature : IFeature, IAdjustableFeature
{
    public static readonly CameraZoomFeature Instance = new();

    const float DefaultSize = 3f;  // game's normal orthographic size
    const float InitialSize = 10f; // a good "whole map" starting point
    const float MaxSize = 20f;
    const float StepSize = 1f;

    readonly List<string> _lines = new();

    GameObject _hiddenShadow;
    bool _shadowWasActive;
    bool _suspended;
    bool _errorLogged;

    CameraZoomFeature() { }

    public string Label => Enabled ? $"Camera zoom: ON ({Value:0.#})" : "Camera zoom: OFF";
    public bool Enabled { get; set; }

    public IReadOnlyList<string> Lines => _lines;

    public float Value { get; private set; } = InitialSize;
    public float Min => DefaultSize;
    public float Max => MaxSize;
    public float Step => StepSize;
    public string ValueText => $"View size: {Value:0.#}";

    /// <summary>True while the feature is on and the camera is actually zoomed out.</summary>
    public bool IsZoomed => Enabled && Value > DefaultSize + 0.001f;

    public void OnEnabled()
    {
        Value = InitialSize;
        Apply();
        UpdateLines();
    }

    public void OnDisabled()
    {
        RestoreDefault();
        _lines.Clear();
    }

    public void Tick() { }

    public void LateTick()
    {
        if (!Enabled) return;

        Apply();
        UpdateLines();
    }

    public void Adjust(float delta)
    {
        Value = Math.Max(Min, Math.Min(Max, Value + delta));
        Apply();
        UpdateLines();
    }

    public void ResetValue()
    {
        Value = DefaultSize;
        Apply();
        UpdateLines();
    }

    void Apply()
    {
        try
        {
            var hud = HudManager.Instance;
            if (hud == null) return; // not in a lobby/match

            // Meetings/exile use the world camera for the table shot; don't fight it.
            if (MeetingHud.Instance != null || ExileController.Instance != null)
            {
                _suspended = true;
                return;
            }

            var cam = Camera.main;
            if (cam == null) return;

            _suspended = false;

            if (Math.Abs(cam.orthographicSize - Value) > 0.001f)
                cam.orthographicSize = Value;

            // The darkness quad is sized for the default view; hide it while zoomed.
            SetShadowHidden(Value > DefaultSize + 0.001f);
        }
        catch (Exception e)
        {
            LogError(e);
        }
    }

    void RestoreDefault()
    {
        try
        {
            var cam = Camera.main;
            if (cam != null) cam.orthographicSize = DefaultSize;

            SetShadowHidden(false);
        }
        catch (Exception e)
        {
            LogError(e);
        }
    }

    /// <summary>
    /// Hides/restores HudManager.ShadowQuad. The original state is remembered so
    /// the game's own shadow logic (dead players, lobby, ...) is not overridden
    /// when zoom returns to normal.
    /// </summary>
    void SetShadowHidden(bool hide)
    {
        var hud = HudManager.Instance;
        var shadow = hud != null ? hud.ShadowQuad : null;
        if (shadow == null) return;

        var shadowObject = shadow.gameObject;

        if (hide)
        {
            if (_hiddenShadow != shadowObject)
            {
                _hiddenShadow = shadowObject;
                _shadowWasActive = shadowObject.activeSelf;
            }

            if (shadowObject.activeSelf)
                shadowObject.SetActive(false);

            return;
        }

        if (_hiddenShadow == null) return;

        // Only restore the exact object we hid; a new round may have replaced it.
        if (_hiddenShadow == shadowObject && shadowObject.activeSelf != _shadowWasActive)
            shadowObject.SetActive(_shadowWasActive);

        _hiddenShadow = null;
    }

    void UpdateLines()
    {
        _lines.Clear();
        _lines.Add(_suspended
            ? "Paused during meetings."
            : "3 = normal view, 20 = whole map. HUD stays full size.");
    }

    void LogError(Exception e)
    {
        if (_errorLogged) return;
        _errorLogged = true;
        Debug.LogError($"[ImposterPeek] Camera zoom failed: {e}");
    }
}
