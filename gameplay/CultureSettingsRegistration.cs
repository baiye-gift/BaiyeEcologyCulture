using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
internal static class CultureSettingsRegistration
{
	internal static bool AddScreenReference(List<DetailsScreen.SideScreenRef> screens, CultureSettingsSideScreen screen)
	{
		if (screens.Any((DetailsScreen.SideScreenRef s) => s.screenPrefab is CultureSettingsSideScreen))
		{
			return false;
		}
		screens.Add(new DetailsScreen.SideScreenRef
		{
			name = "BaiyeCultureSettings",
			screenPrefab = screen,
			screenInstance = screen,
			tab = DetailsScreen.SidescreenTabTypes.Config
		});
		return true;
	}

	private static void Postfix(DetailsScreen __instance)
	{
		List<DetailsScreen.SideScreenRef> list = (List<DetailsScreen.SideScreenRef>)AccessTools.Field(typeof(DetailsScreen), "sideScreens").GetValue(__instance);
		if (!list.Any((DetailsScreen.SideScreenRef s) => s.screenPrefab is CultureSettingsSideScreen))
		{
			ButtonMenuSideScreen buttonMenuSideScreen = list.Select((DetailsScreen.SideScreenRef s) => s.screenPrefab).OfType<ButtonMenuSideScreen>().FirstOrDefault();
			DetailsScreen.SidescreenTab tabOfType = __instance.GetTabOfType(DetailsScreen.SidescreenTabTypes.Config);
			if (buttonMenuSideScreen == null || tabOfType?.bodyInstance == null)
			{
				Debug.LogWarning("[BaiyeEcologyCulture] Native config body/button template unavailable; no global UI changes made.");
				return;
			}
			GameObject gameObject = new GameObject("BaiyeCultureSettings", typeof(RectTransform), typeof(LayoutElement));
			gameObject.SetActive(value: false);
			gameObject.layer = buttonMenuSideScreen.gameObject.layer;
			gameObject.transform.SetParent(tabOfType.bodyInstance.transform, worldPositionStays: false);
			RectTransform component = gameObject.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(0f, 1f);
			component.anchorMax = Vector2.one;
			component.pivot = new Vector2(0.5f, 1f);
			component.sizeDelta = new Vector2(280f, 240f);
			CultureSettingsSideScreen cultureSettingsSideScreen = gameObject.AddComponent<CultureSettingsSideScreen>();
			cultureSettingsSideScreen.ContentContainer = gameObject;
			cultureSettingsSideScreen.ButtonTemplate = buttonMenuSideScreen.buttonPrefab;
			cultureSettingsSideScreen.LabelTemplate = buttonMenuSideScreen.buttonPrefab.GetComponentInChildren<LocText>(includeInactive: true);
			AddScreenReference(list, cultureSettingsSideScreen);
			Debug.Log("[BaiyeEcologyCulture] Registered culture settings instance under Config body; native panels retained.");
		}
	}
}
