using System;
using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(DiscoveredResources), "OnSpawn")]
internal static class CultureInventoryDiscovery
{
	private static void Postfix(DiscoveredResources __instance)
	{
		string[] food = CultureIds.Food;
		foreach (string id in food)
		{
			CultureInventory.RepairDiscovery(__instance, id);
		}
		foreach (CultureSpecies value in Enum.GetValues(typeof(CultureSpecies)))
		{
			foreach (CultureTrait value2 in Enum.GetValues(typeof(CultureTrait)))
			{
				CultureInventory.RepairDiscovery(__instance, CultureIds.Sample(value, value2));
			}
		}
	}
}
