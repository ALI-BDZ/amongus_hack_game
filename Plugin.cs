using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using ImposterPeek.Patches;

namespace ImposterPeek;

/// <summary>Composition root: registers the overlay component and installs patches.</summary>
[BepInPlugin("uni.imposterpeek", "ImposterPeek", "1.0.0")]
public class Plugin : BasePlugin
{
    static bool _overlayRegistered;

    public override void Load()
    {
        RegisterOverlayType();
        AddComponent<Overlay>();

        PatchInstaller.Install(Log);

        Log.LogInfo("ImposterPeek loaded. Press F1 in a match.");
    }

    void RegisterOverlayType()
    {
        if (_overlayRegistered) return;

        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<Overlay>();
            _overlayRegistered = true;
        }
        catch (Exception e)
        {
            // Already injected (e.g. plugin reload) is harmless; anything else is not.
            Log.LogWarning($"ClassInjector.RegisterTypeInIl2Cpp<Overlay> failed: {e.Message}");
        }
    }
}
