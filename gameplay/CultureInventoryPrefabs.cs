using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(Assets), "AddPrefab")]
internal static class CultureInventoryPrefabs
{
	private static void Prefix(KPrefabID prefab)
	{
		if (prefab != null)
		{
			CultureInventory.Configure(prefab);
		}
	}
}
