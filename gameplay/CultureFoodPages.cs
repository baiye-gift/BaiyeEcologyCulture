using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(CodexEntryGenerator), "GenerateFoodEntries")]
internal static class CultureFoodPages
{
	private static void Postfix(Dictionary<string, CodexEntry> __result)
	{
		string[] food = CultureIds.Food;
		foreach (string id in food)
		{
			KeyValuePair<string, CodexEntry> keyValuePair = __result.FirstOrDefault((KeyValuePair<string, CodexEntry> p) => CodexCache.FormatLinkID(p.Key) == CodexCache.FormatLinkID(id));
			if (keyValuePair.Value != null)
			{
				CultureItemCodex.AppendFood(keyValuePair.Value, id, CultureIds.Chinese);
			}
		}
	}
}
