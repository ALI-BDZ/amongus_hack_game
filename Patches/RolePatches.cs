using ImposterPeek.Features;

namespace ImposterPeek.Patches;

/// <summary>Keeps the impostor list in sync with role changes.</summary>
public static class RolePatches
{
    public static void AfterSetRole() => ImposterListFeature.Instance.Capture();

    public static void AfterRpcSetRole() => ImposterListFeature.Instance.Capture();
}
