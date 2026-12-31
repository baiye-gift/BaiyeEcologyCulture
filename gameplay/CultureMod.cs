using HarmonyLib;
using KMod;

namespace Baiye.EcologyCulture;

public sealed class CultureMod : UserMod2
{
	public override void OnLoad(Harmony harmony)
	{
		string text = "STRINGS.BUILDINGS.PREFABS." + "BaiyeCultureChamber".ToUpperInvariant();
		Strings.Add(text + ".NAME", CultureIds.Text("生态培养仓", "Ecological Culture Chamber"));
		Strings.Add(text + ".DESC", CultureIds.Text("自动培养和采收藻类，产物仓空间不足时自动待机。","Automatically grows and harvests algae. Stands by when storage fills."));
		Strings.Add(text + ".EFFECT", CultureIds.Text("使用水或盐水、菌泥或污染土。可选 CO₂ 气管接入后停止环境吸气。供氧优先 240 W，经济培养或食物优先 120 W，自动待机 30 W。藻类和培养残渣可制糖，两种食用藻可加工成合成肉。","Uses Water or Salt Water and slime or polluted dirt. An optional CO₂ pipe replaces ambient intake. Oxygen 240 W, Economy or Food 120 W, standby 30 W. Process algae into sugar and algae-based meat."));
		Strings.Add("STRINGS.MISC.TAGS.BAIYECULTUREORGANICMEDIUM", CultureIds.Text("有机营养料（菌泥/污染土）", "Organic medium (slime / polluted dirt)"));
		base.OnLoad(harmony);
	}
}
