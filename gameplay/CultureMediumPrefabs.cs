using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(Assets), "AddPrefab")]
internal static class CultureMediumPrefabs
{
	private static void Prefix(KPrefabID prefab)
	{
		if (prefab != null && CultureNutrients.Accepts(prefab.PrefabTag))
		{
			prefab.AddTag(CultureNutrients.Tag, serialize: true);
		}
	}
}
