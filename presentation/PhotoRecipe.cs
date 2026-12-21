namespace Baiye.EcologyCulture.Presentation
{
    internal static class PhotoRecipe
    {
        internal const double Carbon = .02, Water = 1.96, Minerals = .02, Oxygen = 1;
        private static string Number(double value) =>
            value > 0 && value < .005 ? "＜0.01" : value.ToString("0.##");

        internal static string Rate(double kg) =>
            kg >= 1 ? Number(kg) + " kg/s" : Number(kg * 1000) + " g/s";

        // The process records oxygen actually committed in the last completed window.
        // All bonus reagents scale with the same gain, including water in salt water.
        internal static string Summary(double oxygen, bool zh)
        {
            double gain = oxygen / Oxygen;
            return (zh ? "额外光合 · 5 秒均值" : "Photosynthesis · 5 s average") +
                (zh ? "\n二氧化碳消耗  " : "\nCO2 used  ") + Rate(gain * Carbon) +
                (zh ? "\n耗水（折纯水）  " : "\nWater equivalent  ") + Rate(gain * Water) +
                (zh ? "\n矿物养分消耗  " : "\nMinerals used  ") + Rate(gain * Minerals) +
                (zh ? "\n氧气产量  " : "\nOxygen produced  ") + Rate(oxygen) +
                (zh ? "\n生物量增产  " : "\nExtra biomass  ") + Rate(gain) +
                (zh ? "\n等效供氧  " : "\nOxygen for  ") + Number(oxygen / .1) +
                (zh ? " 名复制人" : System.Math.Round(oxygen / .1,2) == 1 ? " dupe" : " dupes");
        }

        internal const string Chinese = "基础培养\n800 g 有机营养料 + 200 g 水 → 1 kg 含水生物量，气体净产量为零。\n\n额外光合（每增产 1 kg 生物量）\n消耗　20 g 二氧化碳、1.96 kg 水、20 g 矿物养分\n产出　1 kg 生物量、1 kg 氧气\n\n自动吸收周围 3 格的二氧化碳（最多 4 g/s），无需接气体输入管。缺少二氧化碳或氧气缓存已满时，基础培养仍可继续。\n矿物养分可由 100 g 有机营养料提供，剩余 80 g 成为残渣。盐水按 93% 水和 7% 盐折算。";
        internal const string English = "Base growth\n800 g organic medium + 200 g water → 1 kg wet biomass with no net gas output.\n\nPhotosynthesis per extra kg of biomass\nUses 20 g CO2, 1.96 kg water and 20 g minerals.\nProduces 1 kg biomass and 1 kg oxygen.\n\nCO2 is collected at up to 4 g/s within 3 cells without an inlet pipe. Base growth continues without CO2 or when oxygen storage is full.\n100 g organic medium supplies 20 g minerals and leaves 80 g residue. Salt water counts as 93% water and 7% salt.";
    }
}
