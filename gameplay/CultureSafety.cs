using HarmonyLib;
namespace Baiye.EcologyCulture;

public static class CultureSafety
{
    public static bool Accepts(SimHashes id) => id == SimHashes.Water || id == SimHashes.SaltWater;
    public static bool SugarFits(double freeKg) => freeKg >= 30;
    internal static bool FitsSugar(Storage tank) => tank != null && SugarFits(tank.capacityKg - tank.ExactMassStored());
}

// Filter immediately before the native draw, including packets that arrived
// between the chamber's simulation tick and the liquid network update.
[HarmonyPatch(typeof(ConduitConsumer), "Consume")]
internal static class CultureWaterFilter
{
    private static bool Prefix(ConduitConsumer __instance, ConduitFlow conduit_mgr, int ___utilityCell)
    {
        if (__instance.conduitType != ConduitType.Liquid || __instance.capacityTag != GameTags.Any ||
            __instance.GetComponent<CultureProcess>() == null || !Grid.IsValidCell(___utilityCell)) return true;
        var packet = conduit_mgr.GetContents(___utilityCell);
        return packet.mass <= 0 || CultureSafety.Accepts(packet.element);
    }
}
