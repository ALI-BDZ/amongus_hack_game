using System;
using System.Collections.Generic;
using ImposterPeek.Features;
using UnityEngine;

namespace ImposterPeek;

/// <summary>
/// The F1 menu shell. It only toggles and draws features; all behavior lives
/// in ImposterPeek.Features.
/// </summary>
public class Overlay : MonoBehaviour
{
    public Overlay(IntPtr ptr) : base(ptr) { }

    static readonly IFeature[] Features =
    {
        ImposterListFeature.Instance,
        BodyTracersFeature.Instance,
        PlayerTrackerFeature.Instance,
        CameraZoomFeature.Instance,
    };

    static readonly Color SelectedColor = new(1f, 0.85f, 0.2f, 1f);

    static bool _show;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            _show = !_show;

        for (int i = 0; i < Features.Length; i++)
            Features[i].Tick();
    }

    void LateUpdate()
    {
        for (int i = 0; i < Features.Length; i++)
        {
            var feature = Features[i];
            if (feature.Enabled) feature.LateTick();
        }
    }

    void OnGUI()
    {
        if (!_show) return;

        int lineCount = 0;
        int optionCount = 0;
        int adjustCount = 0;

        for (int i = 0; i < Features.Length; i++)
        {
            var feature = Features[i];
            if (!feature.Enabled) continue;

            lineCount += feature.Lines.Count;
            if (feature is ISelectableFeature selectable)
                optionCount += selectable.Options.Count;
            if (feature is IAdjustableFeature)
                adjustCount++;
        }

        float boxHeight = 32f + Features.Length * 30f + lineCount * 18f
                          + optionCount * 20f + adjustCount * 24f;
        GUI.Box(new Rect(12f, 12f, 340f, boxHeight), "ImposterPeek");

        float y = 40f;
        for (int i = 0; i < Features.Length; i++)
        {
            var feature = Features[i];

            if (GUI.Button(new Rect(24f, y, 316f, 26f), feature.Label))
            {
                bool enable = !feature.Enabled;
                feature.Enabled = enable;

                if (enable) feature.OnEnabled();
                else feature.OnDisabled();
            }
            y += 30f;

            if (!feature.Enabled) continue;

            if (feature is IAdjustableFeature adjustable)
                DrawAdjuster(adjustable, ref y);

            IReadOnlyList<string> lines = feature.Lines;
            for (int j = 0; j < lines.Count; j++)
            {
                GUI.Label(new Rect(28f, y, 312f, 18f), lines[j]);
                y += 18f;
            }

            if (feature is ISelectableFeature selectable)
                DrawOptions(selectable, ref y);
        }
    }

    static void DrawAdjuster(IAdjustableFeature adjustable, ref float y)
    {
        if (GUI.Button(new Rect(28f, y, 30f, 22f), "-"))
            adjustable.Adjust(-adjustable.Step);

        GUI.Label(new Rect(62f, y + 3f, 180f, 18f), adjustable.ValueText);

        if (GUI.Button(new Rect(244f, y, 30f, 22f), "+"))
            adjustable.Adjust(adjustable.Step);

        if (GUI.Button(new Rect(278f, y, 62f, 22f), "Normal"))
            adjustable.ResetValue();

        y += 24f;
    }

    static void DrawOptions(ISelectableFeature selectable, ref float y)
    {
        IReadOnlyList<string> options = selectable.Options;
        Color previous = GUI.color;

        for (int i = 0; i < options.Count; i++)
        {
            bool isSelected = selectable.IsSelected(i);
            GUI.color = isSelected ? SelectedColor : previous;

            string text = $"{(isSelected ? "[x]" : "[ ]")} {options[i]}";
            if (GUI.Button(new Rect(28f, y, 312f, 20f), text))
                selectable.Select(i);

            GUI.color = previous;
            y += 20f;
        }
    }
}
