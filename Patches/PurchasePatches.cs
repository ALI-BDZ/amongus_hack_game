namespace ImposterPeek.Patches;

/// <summary>Unlocks cosmetics by reporting every purchase as owned. Always active.</summary>
public static class PurchasePatches
{
    // Postfix for PlayerPurchasesData.GetPurchase(string itemKey, string bundleKey).
    // Always reports items as owned, so hats, visors, skins, pets, nameplates,
    // bundles and cosmicubes are available in the wardrobe (client-side).
    public static void AfterGetPurchase(ref bool __result)
    {
        __result = true;
    }
}
