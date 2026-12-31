using System;
using System.Collections.Generic;
using STRINGS;
using UnityEngine;

namespace Baiye.EcologyCulture;

public sealed class CultureItems : IMultiEntityConfig
{
	public List<GameObject> CreatePrefabs()
	{
		List<GameObject> list = new List<GameObject>();
		for (int i = 0; i < CultureIds.Food.Length; i++)
		{
			string text = CultureIds.Food[i];
			string text2 = UI.FormatAsLink(CultureIds.Text(CultureIds.FoodZh[i], CultureIds.FoodEn[i]), text.ToUpperInvariant());
			Strings.Add("STRINGS.ITEMS.FOOD." + text.ToUpperInvariant() + ".NAME", text2);
			Strings.Add("STRINGS.ITEMS.FOOD." + text.ToUpperInvariant() + ".DESC", CultureIds.FoodDescription(i));
			GameObject template = Loose(text, text2, CultureIds.FoodAnimations[i], SimHashes.Creature, CultureIds.FoodDescription(i));
			list.Add(EntityTemplates.ExtendEntityToFood(template, new EdiblesManager.FoodInfo(text, CultureIds.Calories[i] * 1000f, CultureIds.Quality[i], 255.15f, 277.15f, (i < 2) ? 1200 : i == 10 ? 2400 : 3600, can_rot: true)));
		}
		GameObject gameObject = Loose("BaiyeCultureResidue", CultureIds.Text("培养残渣", "Spent Culture Residue"), "baiye_culture_item8_kanim", SimHashes.Dirt, CultureIds.Text("来自采收的不可食部分、失活培养物或培养基剩余组分。不可食用或用来接种；可由复制人或清扫器取走并送入堆肥，或搭配藻类在植物粉碎机制糖。", "Inedible harvest, dead culture or spent medium. Not food or inoculum. Remove by duplicant or sweeper for composting or sucrose extraction in the Plant Pulverizer."));
		gameObject.GetComponent<KPrefabID>().AddTag(GameTags.Compostable);
		list.Add(gameObject);
		foreach (CultureSpecies value in Enum.GetValues(typeof(CultureSpecies)))
		{
			GameObject gameObject2 = Loose(CultureIds.Live(value), UI.FormatAsLink(CultureIds.Species(value) + CultureIds.Text("（活体）", " (live)"), CultureIds.Live(value).ToUpperInvariant()), "baiye_culture_item7_kanim", SimHashes.Algae, CultureIds.Species(value) + CultureIds.Text("的活体母株；在培养仓中参与实际生物量账目，不可直接食用。自动采收时才转换为该株产物和残渣；拆除不会绕过采收流程。", " mother culture. Counts as actual living biomass, not edible. Only harvest converts it into species products and residue; demolition cannot bypass harvest."));
			gameObject2.GetComponent<KPrefabID>().AddTag(GameTags.MiscPickupable);
			list.Add(gameObject2);
			foreach (CultureTrait value2 in Enum.GetValues(typeof(CultureTrait)))
			{
				GameObject gameObject3 = Loose(CultureIds.Sample(value, value2), CultureIds.Species(value) + CultureIds.Text("旧版培养样本（可堆肥）", " legacy culture sample (compostable)"), "baiye_culture_item7_kanim", SimHashes.Algae, CultureIds.Text("旧版育种留下的真实材料。已取消采样与外部接种需求；保留原质量、温度及病菌，可以取出并堆肥。不可食用。", "Legacy material from retired breeding. No new sampling or inoculation demand. Original mass, temperature and germs remain; remove and compost. Not edible."));
				gameObject3.GetComponent<KPrefabID>().AddTag(GameTags.Compostable);
				list.Add(gameObject3);
			}
		}
		EdiblesManager.ClearSaveFoodCache();
		return list;
	}

	private static GameObject Loose(string id, string name, string anim, SimHashes element, string description)
	{
		Strings.Add("STRINGS.MISC.TAGS." + id.ToUpperInvariant(), name);
		return EntityTemplates.CreateLooseEntity(id, name, description, 1f, unitMass: false, Assets.GetAnim(anim), "object", Grid.SceneLayer.Front, EntityTemplates.CollisionShape.RECTANGLE, 0.6f, 0.4f, isPickupable: true, 0, element);
	}

	public void OnPrefabInit(GameObject inst)
	{
	}

	public void OnSpawn(GameObject inst)
	{
		KPrefabID component = inst.GetComponent<KPrefabID>();
		CultureInventory.Configure(component);
		string name = component.PrefabTag.Name;
		if (name.StartsWith("BaiyeLiveCulture", StringComparison.Ordinal))
		{
			component.AddTag(GameTags.MiscPickupable);
		}
		if (DiscoveredResources.Instance != null)
		{
			CultureInventory.RepairDiscovery(DiscoveredResources.Instance, name);
		}
	}
}
