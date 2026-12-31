namespace Baiye.EcologyCulture;

public static class CultureIds
{
	public const string Building = "BaiyeCultureChamber";

	public const string Meat = "BaiyeAlgaeMeat";

	public const string Residue = "BaiyeCultureResidue";

	public static readonly string[] Food = new string[] { "BaiyeSpirulinaPaste", "BaiyeSalineLeaves", "BaiyeAlgaePorridge", "BaiyeAlgaeCake", "BaiyeSeaweedChips", "BaiyeAlgaeWrap", "BaiyeAlgaeTofu", "BaiyeMixedAlgaeMash", "BaiyeSalineAlgaeCake", "BaiyeMixedAlgaeStew", Meat };

	public static readonly string[] FoodZh = new string[] { "螺旋藻泥", "盐生藻叶", "藻泥粥", "藻麦饼", "盐藻脆片", "菌菇藻卷", "藻酱豆腐", "双藻糊", "盐藻麦饼", "双藻菌菇煲", "合成肉" };

	public static readonly string[] FoodEn = new string[] { "Spirulina Paste", "Saline Algae Leaves", "Algae Porridge", "Algae Wheat Cakes", "Seaweed Chips", "Mushroom Algae Wrap", "Algae Tofu", "Mixed Algae Mash", "Saline Algae Wheat Cakes", "Mixed Algae Mushroom Stew", "Algae-Based Meat" };

	public static readonly float[] Calories = new float[] { 4000f, 2000f, 2666.6667f, 3280f, 2000f, 2742.8572f, 3485.7144f, 2000f, 1680f, 2900f, 1600f };

	public static readonly int[] Quality = new int[] { -1, 0, 0, 1, 1, 3, 4, 0, 2, 3, -1 };

	public static readonly string[] FoodAnimations = new string[] { "baiye_culture_item0_kanim", "baiye_culture_item1_kanim", "baiye_culture_item2_kanim", "baiye_culture_item3_kanim", "baiye_culture_item4_kanim", "baiye_culture_item5_kanim", "baiye_culture_item6_kanim", "baiye_culture_item2_kanim", "baiye_culture_item3_kanim", "baiye_culture_item5_kanim", "baiye_culture_meat_kanim" };

	public static bool Chinese
	{
		get
		{
			if (Localization.GetLocale() != null)
			{
				return Localization.GetLocale().Code.StartsWith("zh");
			}
			return true;
		}
	}

	public static string Live(CultureSpecies s)
	{
		return "BaiyeLiveCulture" + s;
	}

	public static string Sample(CultureSpecies s, CultureTrait t)
	{
		return "BaiyeCultureSample" + s.ToString() + t;
	}

	public static string Product(CultureSpecies s)
	{
		if (s != CultureSpecies.Green)
		{
			return Food[(s != CultureSpecies.Spirulina) ? 1u : 0u];
		}
		return "Algae";
	}

	public static string Text(string zh, string en)
	{
		if (!Chinese)
		{
			return en;
		}
		return zh;
	}

	public static string Species(CultureSpecies s)
	{
		return Text((new string[3] { "基础绿藻", "螺旋藻", "盐生藻" })[(int)s], s.ToString());
	}

	public static string Trait(CultureTrait t)
	{
		return Text((new string[5] { "基础株", "耐热株", "低耗株", "速生株", "高营养株" })[(int)t], t.ToString());
	}

	public static string SampleSource(CultureTrait t)
	{
		return Text((new string[5] { "基础株可直接采样，不需筛选经历。", "温度至少 34°C，累计 1800 秒实际培养后采样。", "保种策略下累计 1800 秒实际生长后采样；满仓维护不计。", "食物优先策略下累计 1800 秒实际培养后采样。", "有机营养料库存至少 10 kg，累计 1800 秒实际培养后采样。" })[(int)t], (new string[5] { "Base sampling needs no selection exposure.", "Cultivate at 34 C or above for 1800 paid growth seconds, then sample.", "Grow under Preserve for 1800 paid seconds, then sample; maintenance does not count.", "Cultivate under Food for 1800 paid growth seconds, then sample.", "Keep at least 10 kg organic medium during 1800 paid growth seconds, then sample." })[(int)t]);
	}

	public static string FoodDescription(int n)
	{
		if (n == 10) return Text("800 g 螺旋藻泥、900 g 盐生藻叶和 300 g 水压制成 2 kg 合成肉。可直接吃或用电动烤炉制成 1 kg 烤肉串。留作原料时可在口粮权限中禁食。","Press 800 g paste, 900 g leaves and 300 g water into 2 kg of algae-based meat. Eat raw or grill into 1 kg of Barbeque. Restrict raw consumption to reserve it for cooking.");
		return Text((new string[10] { "培养仓自动采收螺旋藻所得的可食藻泥。可直接食用，或与水制粥、与冰霜小麦制饼，并用于燃气灶的藻卷与豆腐。应及时取走冷藏。", "培养仓自动采收盐生藻所得的可食藻叶。可直接食用、电动烤炉烤成脆片，或用于燃气灶的藻卷与豆腐。盐与不可食残渣另行收集。", "食物压制器把 1 kg 螺旋藻泥与 500 g 水制成 1.5 kg 藻泥粥。含水增加重量，配方总热量为 4000 千卡；冷藏保存。", "电动烤炉把 1 kg 螺旋藻泥与 250 g 冰霜小麦制成 1.25 kg 藻麦饼，整批 4100 千卡；冷藏保存。", "电动烤炉把 1 kg 盐生藻叶烤成 1 kg 盐藻脆片，整批 2000 千卡，品质高于生藻叶；仍需冷藏。", "燃气灶将 1 kg 煎蘑菇、500 g 盐生藻叶与 250 g 螺旋藻泥制成 1.75 kg 菌菇藻卷，整批 4800 千卡；冷藏保存。", "燃气灶将 1 kg 豆腐、500 g 螺旋藻泥与 250 g 盐生藻叶制成 1.75 kg 藻酱豆腐，整批 6100 千卡；冷藏保存。", "食物压制器把 500 g 螺旋藻泥、500 g 盐生藻叶与 500 g 水混成 1.5 kg 双藻糊，整批 3000 千卡、品质 0。沿用原料平均温度，冷藏保存。", "电动烤炉把 1 kg 盐生藻叶与 250 g 冰霜小麦制成 1.25 kg 盐藻麦饼，整批 2100 千卡、品质 2。小麦热量为模组玩法预算，冷藏保存。", "燃气灶把 1 kg 煎蘑菇、500 g 螺旋藻泥与 500 g 盐生藻叶制成 2 kg 双藻菌菇煲，整批 5800 千卡、品质 3；冷藏保存。" })[n], (new string[10] { "Edible spirulina harvest. Eat directly or use in porridge, wheat cakes, wraps and tofu. Remove promptly and refrigerate.", "Edible saline-algae harvest. Eat directly, grill into chips or use in wraps and tofu. Salt and inedible residue are separate products.", "Musher recipe: 1 kg spirulina paste + 500 g water yields 1.5 kg porridge, 4000 kcal per batch. Refrigerate.", "Grill recipe: 1 kg spirulina paste + 250 g sleet wheat yields 1.25 kg cakes, 4100 kcal per batch. Refrigerate.", "Grill recipe: 1 kg saline leaves yields 1 kg chips, 2000 kcal per batch with improved quality. Refrigerate.", "Gas range: 1 kg fried mushroom + 500 g saline leaves + 250 g spirulina paste yields 1.75 kg wraps, 4800 kcal per batch. Refrigerate.", "Gas range: 1 kg tofu + 500 g spirulina paste + 250 g saline leaves yields 1.75 kg algae tofu, 6100 kcal per batch. Refrigerate.", "Musher: 500 g paste + 500 g leaves + 500 g water yields 1.5 kg mixed mash, 3000 kcal, quality 0. Inherits average ingredient temperature. Refrigerate.", "Grill: 1 kg leaves + 250 g sleet wheat yields 1.25 kg saline cakes, 2100 kcal, quality 2. Wheat calories are a mod gameplay budget. Refrigerate.", "Gas range: 1 kg fried mushroom + 500 g paste + 500 g leaves yields 2 kg mixed stew, 5800 kcal, quality 3. Refrigerate." })[n]);
	}
}
