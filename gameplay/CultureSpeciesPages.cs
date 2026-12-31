using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch]
internal static class CultureSpeciesPages
{
	private static void Postfix(Dictionary<string, CodexEntry> __result)
	{
		if (CodexCache.entries != null)
		{
			CultureItemCodex.AddSpecies(__result, CodexCache.entries, CultureIds.Chinese, delegate(string id, CodexEntry e)
			{
				CodexCache.AddEntry(id, e);
			});
		}
	}

	private static MethodInfo TargetMethod()
	{
		return AccessTools.Method("CodexEntryGenerator_Plants:GenerateEntries") ?? AccessTools.Method("CodexEntryGenerator:GeneratePlantEntries");
	}
}
