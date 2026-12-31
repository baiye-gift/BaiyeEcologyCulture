using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(EnergyConsumer), "SetConnectionStatus")]
internal static class CulturePaidPower
{
	private static void Prefix(EnergyConsumer __instance, out float __state)
	{
		__state = ((__instance.GetComponent<CultureProcess>() != null) ? __instance.WattsUsed : 0f);
	}

	private static void Postfix(EnergyConsumer __instance, CircuitManager.ConnectionStatus connection_status, float __state)
	{
		if (__state > 0f)
		{
			__instance.GetComponent<CultureProcess>()?.Settle(__state, connection_status == CircuitManager.ConnectionStatus.Powered);
		}
	}
}
