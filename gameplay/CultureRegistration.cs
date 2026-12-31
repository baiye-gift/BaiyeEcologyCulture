using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(Db), "Initialize")]
internal static class CultureRegistration
{
	private static void Postfix()
	{
		ModUtil.AddBuildingToPlanScreen("Food", "BaiyeCultureChamber");
		Tech tech = Db.Get().Techs.Get("FoodRepurposing") ?? Db.Get().Techs.Get("Agriculture");
		if (tech != null && !tech.unlockedItemIDs.Contains("BaiyeCultureChamber"))
		{
			tech.unlockedItemIDs.Add("BaiyeCultureChamber");
		}
	}
}
