using System.Collections.Generic;

namespace ImposterPeek.Features;

/// <summary>
/// A self-contained visual feature. The overlay draws its toggle row and info
/// lines; the feature owns its behavior.
/// </summary>
public interface IFeature
{
    /// <summary>Text shown on the feature's toggle button.</summary>
    string Label { get; }

    bool Enabled { get; set; }

    /// <summary>Extra info rows drawn under the button while enabled.</summary>
    IReadOnlyList<string> Lines { get; }

    /// <summary>Called by the overlay right after the feature is turned on.</summary>
    void OnEnabled();

    /// <summary>Called by the overlay right after the feature is turned off.</summary>
    void OnDisabled();

    /// <summary>Per-frame work that should happen before the camera/player move.</summary>
    void Tick();

    /// <summary>Per-frame work after movement (drawing, positioning).</summary>
    void LateTick();
}

/// <summary>
/// A feature with a numeric value the menu can nudge with - / + and reset.
/// The overlay renders a slider-like row under the feature button.
/// </summary>
public interface IAdjustableFeature : IFeature
{
    float Value { get; }
    float Min { get; }
    float Max { get; }
    float Step { get; }

    /// <summary>Short text for the current value, shown between the buttons.</summary>
    string ValueText { get; }

    /// <summary>Moves the value by <paramref name="delta"/>, clamped to Min/Max.</summary>
    void Adjust(float delta);

    /// <summary>Restores the value to the feature's default.</summary>
    void ResetValue();
}

/// <summary>
/// A feature that lets the player pick entries from a list (e.g. player names).
/// The overlay renders <see cref="Options"/> as clickable rows under the feature.
/// </summary>
public interface ISelectableFeature : IFeature
{
    IReadOnlyList<string> Options { get; }

    /// <summary>Whether the option at <paramref name="index"/> is currently selected.</summary>
    bool IsSelected(int index);

    /// <summary>Called when the overlay row at <paramref name="index"/> is clicked.</summary>
    void Select(int index);
}
