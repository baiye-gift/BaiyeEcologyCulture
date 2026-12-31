using System;
using System.Collections.Generic;
using System.Linq;

namespace Baiye.EcologyCulture;

public static class CultureItemCodex
{
	public static string Description(CultureSpecies species, bool zh)
	{
		if (!zh)
		{
			return (new string[3] { "Internal standard green culture. Range 10–40 C, up to 320 or 210 g/s including photosynthesis. Harvest yields native algae for oxygen production and other native uses, not edible food or fridge cargo. Living culture is not edible.", "Internal standard spirulina culture. Range 20–38 C, up to 12000 kcal/cycle. A healthy 4 kg harvest yields 3.2 kg paste and 0.8 kg residue; stress lowers the edible fraction. Paste has 4000 kcal/kg, quality -1; eat, refrigerate or cook it.", "Internal standard saline culture. Range 15–42 C, up to 6600 kcal/cycle. Prefers salt water, accepts fresh water. A healthy 4 kg harvest yields 2.6 kg edible leaves and 1.4 kg residue; salt accumulates separately. Leaves have 2000 kcal/kg, quality 0; eat, refrigerate or cook them." })[(int)species];
		}
		return (new string[3] { "基础绿藻是培养仓内置的普通培养种。10–40°C，满光合产藻 320 或 210 g/s。采收原版藻类，供制氧或其他原版用途，不可直接食用或放入冰箱。母株不可食用。", "螺旋藻是培养仓内置的普通培养种。20–38°C，食物档最高 12000 千卡/周期。健康采收每 4 kg 母株得到 3.2 kg 螺旋藻泥、0.8 kg 培养残渣；受损时可食比例下降。藻泥 4000 千卡/kg、品质 -1，可直接食用、冷藏或用于厨房配方。", "盐生藻是培养仓内置的普通培养种。15–42°C，食物档最高 6600 千卡/周期，优先使用盐水，也接受清水。健康采收每 4 kg 母株得到 2.6 kg 盐生藻叶、1.4 kg 培养残渣；盐水中的盐另行累积。藻叶 2000 千卡/kg、品质 0，可食用、冷藏并用于厨房配方。" })[(int)species];
	}

	public static void AddSpecies(Dictionary<string, CodexEntry> category, Dictionary<string, CodexEntry> cache, bool zh, Action<string, CodexEntry> register = null)
	{
		foreach (CultureSpecies value2 in Enum.GetValues(typeof(CultureSpecies)))
		{
			string text = CodexCache.FormatLinkID(CultureIds.Live(value2));
			if (!cache.TryGetValue(text, out var value))
			{
				string name = (zh ? (new string[3] { "基础绿藻", "螺旋藻", "盐生藻" })[(int)value2] : value2.ToString());
				value = new CodexEntry("PLANTS", new List<ContentContainer>(), name)
				{
					id = text,
					parentId = "PLANTS",
					iconPrefabID = CultureIds.Live(value2)
				};
				if (register != null)
				{
					register(text, value);
				}
				else
				{
					cache.Add(text, value);
				}
			}
			Append(value, text, zh ? "培养条件与产物" : "Culture and harvest", Description(value2, zh));
			category[text] = value;
		}
	}

	public static void AppendFood(CodexEntry entry, string id, bool zh)
	{
		if (CultureInventory.IsFood(id) && entry != null)
		{
			Append(entry, id, zh ? "培养与保存" : "Source and storage", zh ? "来自生态培养仓的采收或藻类厨房配方。属于原生可食用食品，可在冰箱/口粮箱中选择，并按原生新鲜度规则保存。三种培养藻类介绍在植物分类；活体母株与旧版样本不是食品。详细原料用量见本页厨房配方。" : "Produced by culture harvest or algae kitchen recipes. Native edible food selectable in refrigerators and ration boxes, using normal freshness rules. Culture guides are under Plants; mother cultures and legacy samples are not food. Kitchen recipes on this page list actual ingredients.");
		}
	}

	private static void Append(CodexEntry entry, string id, string title, string text)
	{
		string marker = "BAIYE_CULTURE_ITEM_" + CodexCache.FormatLinkID(id);
		if (!entry.contentContainers.Any((ContentContainer c) => c != null && c.content?.OfType<CodexText>().Any((CodexText t) => t.messageID == marker) == true))
		{
			entry.AddContentContainer(new ContentContainer(new List<ICodexWidget>
			{
				new CodexText(title, CodexTextStyle.Subtitle, marker),
				new CodexText(text)
			}, ContentContainer.ContentLayout.Vertical));
		}
	}
}
