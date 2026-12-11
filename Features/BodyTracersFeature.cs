using System;
using System.Collections.Generic;
using ImposterPeek.Utilities;
using UnityEngine;

namespace ImposterPeek.Features;

/// <summary>
/// Draws a world-space tracer line from the local player to every unreported
/// dead body, and lists their distance/direction in the menu.
/// </summary>
public sealed class BodyTracersFeature : IFeature
{
    public static readonly BodyTracersFeature Instance = new();

    const string DeadBodyTag = "DeadBody";
    const float ScanInterval = 0.25f;

    static readonly Color NearColor = new(1f, 0.92f, 0.25f, 1f);
    static readonly Color MidColor = new(1f, 0.55f, 0.15f, 1f);
    static readonly Color FarColor = new(1f, 0.25f, 0.25f, 1f);
    static readonly string[] NoBodiesLine = { "No unreported bodies." };

    readonly List<string> _lines = new();
    float _nextScan;
    bool _scanErrorLogged;
    bool _tracerErrorLogged;

    BodyTracersFeature() { }

    public string Label => $"Dead body tracers: {(Enabled ? $"ON ({_lines.Count})" : "OFF")}";
    public bool Enabled { get; set; }
    public IReadOnlyList<string> Lines => _lines.Count > 0 ? _lines : NoBodiesLine;

    public void OnEnabled()
    {
        _nextScan = 0f;
        ScanBodies();
    }

    public void OnDisabled()
    {
        HideTracers();
        _lines.Clear();
    }

    public void Tick()
    {
        if (!Enabled) return;
        if (Time.time < _nextScan) return;

        _nextScan = Time.time + ScanInterval;
        ScanBodies();
    }

    public void LateTick()
    {
        if (!Enabled) return;
        DrawTracers();
    }

    void ScanBodies()
    {
        _lines.Clear();

        try
        {
            var player = PlayerControl.LocalPlayer;
            Vector3 origin = player != null ? player.transform.position : new Vector3(0f, 0f, 0f);

            foreach (var bodyObject in GameObject.FindGameObjectsWithTag(DeadBodyTag))
            {
                if (bodyObject == null) continue;

                var body = bodyObject.GetComponent<DeadBody>();
                if (body == null || body.Reported) continue;

                Vector3 position = bodyObject.transform.position;
                _lines.Add(
                    $"BODY {_lines.Count + 1} - {GameMath.Distance(origin, position):0}m " +
                    GameMath.CompassDirection(origin, position));
            }

            _scanErrorLogged = false;
        }
        catch (Exception e)
        {
            LogScanError(e);
        }
    }

    void DrawTracers()
    {
        try
        {
            var player = PlayerControl.LocalPlayer;
            if (player == null) return;

            Vector3 origin = player.transform.position;

            foreach (var bodyObject in GameObject.FindGameObjectsWithTag(DeadBodyTag))
            {
                if (bodyObject == null) continue;

                var body = bodyObject.GetComponent<DeadBody>();
                if (body == null) continue;

                var line = TracerLine.GetOrCreate(bodyObject);
                if (line == null) continue;

                if (body.Reported)
                {
                    line.enabled = false;
                    continue;
                }

                Vector3 target = bodyObject.transform.position;
                TracerLine.Set(line, origin, target, ColorFor(GameMath.Distance(origin, target)));
            }

            _tracerErrorLogged = false;
        }
        catch (Exception e)
        {
            LogTracerError(e);
        }
    }

    void HideTracers()
    {
        try
        {
            foreach (var bodyObject in GameObject.FindGameObjectsWithTag(DeadBodyTag))
                if (bodyObject != null) TracerLine.Hide(bodyObject);
        }
        catch (Exception e)
        {
            LogTracerError(e);
        }
    }

    static Color ColorFor(float distance)
    {
        if (distance < 8f) return NearColor;
        if (distance < 18f) return MidColor;
        return FarColor;
    }

    void LogScanError(Exception e)
    {
        if (_scanErrorLogged) return;
        _scanErrorLogged = true;
        Debug.LogError($"[ImposterPeek] Dead-body scan failed: {e}");
    }

    void LogTracerError(Exception e)
    {
        if (_tracerErrorLogged) return;
        _tracerErrorLogged = true;
        Debug.LogError($"[ImposterPeek] Body tracer failed: {e}");
    }
}
