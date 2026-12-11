using System;
using UnityEngine;

namespace ImposterPeek.Utilities;

/// <summary>
/// Owns everything about creating and driving a world-space LineRenderer tracer.
/// Uses the game's own HatManager.PlayerMaterial (Shader.Find is stripped) and
/// falls back between the modern and legacy LineRenderer APIs.
/// </summary>
internal static class TracerLine
{
    const string DefaultChildName = "ImposterPeekTracer";
    const float Width = 0.05f;
    const int SortingOrder = 500;
    const int VertexCount = 2;

    static readonly Color White = new(1f, 1f, 1f, 1f);

    static Material _material;
    static bool _materialWarned;
    static bool _modernApi = true;
    static bool _modernApiResolved;
    static bool _setupWarned;

    /// <summary>Finds the tracer child on a host object, creating it on first use.</summary>
    public static LineRenderer GetOrCreate(GameObject host, string childName = DefaultChildName)
    {
        Transform existing = host.transform.Find(childName);
        if (existing != null)
        {
            var found = existing.GetComponent<LineRenderer>();
            if (found != null) return found;
        }

        var material = GetMaterial();
        if (material == null) return null;

        var tracerObject = new GameObject(childName);
        tracerObject.transform.SetParent(host.transform, false);

        var created = tracerObject.AddComponent<LineRenderer>();
        Configure(created, material);
        return created;
    }

    /// <summary>Points the tracer from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static void Set(LineRenderer line, Vector3 from, Vector3 to, Color color)
    {
        line.SetPosition(0, from);
        line.SetPosition(1, to);

        try { line.SetColors(color, color); }
        catch { try { line.startColor = color; line.endColor = color; } catch { } }

        line.enabled = true;
    }

    /// <summary>Hides the tracer attached to a host object.</summary>
    public static void Hide(GameObject host, string childName = DefaultChildName)
    {
        Transform tracer = host.transform.Find(childName);
        if (tracer == null) return;

        var line = tracer.GetComponent<LineRenderer>();
        if (line != null) line.enabled = false;
    }

    static Material GetMaterial()
    {
        if (_material != null) return _material;

        try
        {
            var hats = HatManager.Instance;
            if (hats != null) _material = hats.PlayerMaterial;
        }
        catch (Exception e)
        {
            if (!_materialWarned)
                Debug.LogError($"[ImposterPeek] Could not get HatManager.PlayerMaterial: {e}");
            _materialWarned = true;
        }

        if (_material == null && !_materialWarned)
        {
            Debug.LogWarning("[ImposterPeek] Line material unavailable; body tracers disabled.");
            _materialWarned = true;
        }

        return _material;
    }

    static void Configure(LineRenderer line, Material material)
    {
        try { line.material = material; } catch { }
        try { line.useWorldSpace = true; } catch { }

        if (TrySetPositionCount(line))
        {
            try { line.startWidth = Width; line.endWidth = Width; } catch { }
            try { line.startColor = White; line.endColor = White; } catch { }
        }
        else
        {
            try { line.SetWidth(Width, Width); } catch { }
            try { line.SetColors(White, White); } catch { }
        }

        try { line.sortingOrder = SortingOrder; } catch { }
        try { line.numCapVertices = 2; } catch { }
    }

    static bool TrySetPositionCount(LineRenderer line)
    {
        if (_modernApiResolved && !_modernApi) return false;

        try
        {
            line.positionCount = VertexCount;
            _modernApi = true;
            _modernApiResolved = true;
            return true;
        }
        catch (Exception e)
        {
            _modernApi = false;
            _modernApiResolved = true;

            if (!_setupWarned)
                Debug.LogWarning(
                    $"[ImposterPeek] LineRenderer.positionCount unavailable, using legacy API: {e.GetType().Name}");
            _setupWarned = true;

            return false;
        }
    }
}
