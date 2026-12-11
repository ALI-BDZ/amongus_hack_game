using System;
using BepInEx.Logging;
using HarmonyLib;

namespace ImposterPeek.Patches;

/// <summary>Installs every Harmony patch, reporting failures without aborting the plugin.</summary>
public static class PatchInstaller
{
    public static void Install(ManualLogSource log)
    {
        var harmony = new Harmony("uni.imposterpeek");

        TryPatch(harmony, log,
            typeof(RoleManager), "SetRole",
            typeof(RolePatches), nameof(RolePatches.AfterSetRole));

        TryPatch(harmony, log,
            typeof(PlayerControl), "RpcSetRole",
            typeof(RolePatches), nameof(RolePatches.AfterRpcSetRole));

        TryPatch(harmony, log,
            typeof(PlayerPurchasesData), "GetPurchase",
            typeof(PurchasePatches), nameof(PurchasePatches.AfterGetPurchase));

        // Keeps HUD clicks aligned when the gameplay camera is zoomed.
        TryPatch(harmony, log,
            typeof(Controller), "Update",
            typeof(InputPatches), nameof(InputPatches.AfterControllerUpdate));

        TryPatch(harmony, log,
            typeof(PassiveButtonManager), "GetTouch",
            typeof(InputPatches), nameof(InputPatches.AfterGetTouch));
    }

    static void TryPatch(
        Harmony harmony,
        ManualLogSource log,
        Type targetType,
        string methodName,
        Type postfixType,
        string postfixName)
    {
        try
        {
            var target = AccessTools.Method(targetType, methodName);
            if (target == null)
            {
                log.LogWarning($"method {targetType.Name}.{methodName} not found");
                return;
            }

            var postfix = AccessTools.Method(postfixType, postfixName);
            if (postfix == null)
            {
                log.LogWarning($"postfix {postfixType.Name}.{postfixName} not found");
                return;
            }

            harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            log.LogInfo($"patched {targetType.Name}.{methodName}");
        }
        catch (Exception e)
        {
            log.LogError($"patch {targetType.Name}.{methodName} failed: {e}");
        }
    }
}
