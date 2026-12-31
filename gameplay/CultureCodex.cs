using System;
using System.Collections.Generic;
using System.Linq;

namespace Baiye.EcologyCulture;

public static class CultureCodex
{
	public static void Attach(BuildingDef def, Func<bool> language = null)
	{
		Func<CodexEntry, CodexEntry> previous = def.ExtendCodexEntry;
		def.ExtendCodexEntry = (CodexEntry entry) => Append((previous != null) ? previous(entry) : entry, def.PrefabID, (language != null) ? language() : CultureIds.Chinese);
	}

	public static CodexEntry Append(CodexEntry entry, string id, bool chinese)
	{
		if (entry == null || id != "BaiyeCultureChamber")
		{
			return entry;
		}
		string marker = "BAIYE_ECOLOGY_GUIDE_" + id;
		if (entry.contentContainers.Any((ContentContainer c) => c != null && c.content != null && c.content.OfType<CodexText>().Any((CodexText t) => t.messageID == marker)))
		{
			return entry;
		}
		string[] array = Sections(chinese);
		for (int num = 0; num < array.Length; num += 2)
		{
			entry.AddContentContainer(new ContentContainer(new List<ICodexWidget>
			{
				new CodexText(array[num], CodexTextStyle.Subtitle, (num == 0) ? marker : null),
				new CodexText(array[num + 1])
			}, ContentContainer.ContentLayout.Vertical));
		}
		return entry;
	}

	public static string[] Sections(bool zh)
	{
		return zh ? new[] {
			"接种与管路","水或盐水 (-1,0)，氧气输出 (1,0)，可选 CO₂ 输入 (-1,2)。环境吸气 4 g/s，储备 20 g。接管后只从管道补气，最高 10 g/s，储备 200 g。空管不回退。旧仓穿管需在设置中确认。接种 2 kg 约需 120 秒。",
			"基础与光合","800 g 菌泥或污染土与 200 g 水形成 1 kg 基础生物量。额外增产 1 kg 消耗 20 g CO₂、1.96 kg 水和 20 g 矿物，产生 1 kg 氧气。100 g 有机料可供矿物并产生 80 g 残渣。盐水按 93% 水、7% 盐结算。",
			"两种策略","供氧优先 240 W，18 kg 收 4 kg；经济培养或食物优先 120 W，12 kg 收 4 kg。满光合绿藻分别产藻 320 / 210 g/s、产氧 160 / 70 g/s。健康和供料影响实收。",
			"食用藻","满光合供氧 / 食物档螺旋藻 11520 / 12000 千卡每周期，盐生藻 6240 / 6600。平均收益按生长折算，实际按批采收。每 50 千卡整份出仓，请及时冷藏。",
			"藻类深加工","藻类制糖：植物粉碎机用 40 kg 藻类和 2 kg 残渣得到 4 kg 蔗糖、30 kg 污染水和 8 kg 泥土。请分流排液。食物压制器将 800 g 藻泥、900 g 藻叶和 300 g 水制成 2 kg 合成肉，可烤成 1 kg 烤肉串。",
			"运行与换种","产物仓不足 4 kg 空间时自动待机，若有水、营养、适温和 30 W 电力则维持健康并自动恢复。缺 CO₂ 或氧堵仅暂停光合。禁用或缺料会损失健康，失活需重新接种。换种回收旧株并过滤、清洗。盐与残渣分别累计 5 kg 自动排出。"
		} : new[] {
			"Startup","Water or salt water (-1,0), oxygen out (1,0), optional CO₂ inlet (-1,2). Ambient 4 g/s to 20 g. Pipe 10 g/s to 200 g, no fallback when empty. Confirm pre-existing pipes in settings. Inoculation takes 120 s for 2 kg.",
			"Growth","800 g slime or polluted dirt and 200 g water form 1 kg biomass. An extra kg uses 20 g CO₂, 1.96 kg water and 20 g minerals and releases 1 kg oxygen. 100 g organic medium supplies minerals with 80 g residue. Salt water yields 7% salt.",
			"Strategies","Oxygen 240 W harvests 4 kg at 18 kg. Economy or Food 120 W harvests 4 kg at 12 kg. Green algae yield up to 320 / 210 g/s and oxygen 160 / 70 g/s.",
			"Food","Full photosynthesis, Oxygen / Food: spirulina 11520 / 12000 kcal per cycle, saline algae 6240 / 6600. Long-term rates, batch harvests. Refrigerate promptly.",
			"Processing","Plant Pulverizer: 40 kg algae and 2 kg residue yield 4 kg sucrose, 30 kg polluted water and 8 kg dirt. Separate liquid outputs. Mush 800 g paste, 900 g leaves and 300 g water into 2 kg algae-based meat. Grill for 1 kg Barbeque.",
			"Troubleshooting","Below 4 kg free space, standby maintains health with water, nutrients, suitable temperature and 30 W. No CO₂ or full oxygen storage stops only photosynthesis. Disabling can kill the culture. Switching recovers, filters and cleans. Salt and residue eject separately at 5 kg."
		};
	}
}
