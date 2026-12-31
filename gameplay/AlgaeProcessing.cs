using System.Collections.Generic;
using HarmonyLib;
using Part = ComplexRecipe.RecipeElement;
using Temp = ComplexRecipe.RecipeElement.TemperatureOperation;
using static Baiye.EcologyCulture.CultureIds;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(MilkPressConfig), "ConfigureBuildingTemplate")]
internal static class AlgaeProcessing
{
    internal static ComplexRecipe Sugar { get; private set; }

    // ComplexRecipeManager derives a fresh instance during PostProcess.
    internal static bool IsSugar(ComplexRecipe recipe) =>
        Sugar != null && recipe != null && recipe.id == Sugar.id;

    private static ComplexRecipe Register(string building, Part[] inputs, Part[] outputs,
        float seconds, string label, string hint)
    {
        string id = ComplexRecipeManager.MakeRecipeID(building, inputs, outputs);
        return ComplexRecipeManager.Get().GetRecipe(id) ?? new ComplexRecipe(id, inputs, outputs)
        {
            time = seconds,
            sortOrder = 20000,
            nameDisplay = ComplexRecipe.RecipeNameDisplay.Custom,
            customName = label,
            customSpritePrefabID = outputs[0].material.Name,
            description = hint,
            fabricators = new List<Tag> { new Tag(building) }
        };
    }

    internal static void RegisterKitchen()
    {
        Register("MicrobeMusher",
            new[] { new Part(Food[0], .8f), new Part(Food[1], .9f), new Part("Water", .3f) },
            new[] { new Part(Meat, 2, Temp.AverageTemperature) }, 40, Text("合成肉","Algae-Based Meat"), FoodDescription(10));
        Register("CookingStation", new[] { new Part(Meat, 2) },
            new[] { new Part("CookedMeat", 1, Temp.Heated) }, TUNING.FOOD.RECIPES.STANDARD_COOK_TIME,
            Text("烤肉串（合成肉）","Barbeque (Algae-Based Meat)"),
            Text("2 kg 合成肉烤成 1 kg 原版烤肉串（4000 千卡），食用计入肉食成就。",
                 "Grill 2 kg of algae-based meat into 1 kg of regular Barbeque (4000 kcal). Counts towards Carnivore when eaten."));
    }

    private static void Postfix()
    {
        Sugar = Register("MilkPress", new[] { new Part("Algae",40), new Part(Residue,2) },
            new[] { new Part("Sucrose",4), new Part("DirtyWater",30,Temp.AverageTemperature,true),
                    new Part("Dirt",8) }, 40, Text("藻类制糖","Algae Sugar Extraction"),
            Text("消耗 40 kg 藻类和 2 kg 培养残渣。污染水走共用液体出口，请分流并预留制氧用藻。",
                 "Uses 40 kg algae and 2 kg spent culture residue. Separate polluted water from other liquid outputs and reserve algae for oxygen."));
    }
}

// Only gate our own order. Vanilla transfers the liquid to outStorage and the
// shared dispenser keeps draining even while the next order waits for room.
[HarmonyPatch(typeof(ComplexFabricator), "HasIngredients")]
internal static class SugarCapacity
{
    private static void Postfix(ComplexFabricator __instance, ComplexRecipe recipe, Storage storage, ref bool __result)
    {
        if (!__result || !AlgaeProcessing.IsSugar(recipe) || storage != __instance.inStorage) return;
        var tank = __instance.outStorage;
        if (!CultureSafety.FitsSugar(tank))
        {
            __result = false;
            return;
        }
        float algae = 0, residue = 0;
        foreach (var item in storage.items)
        {
            if (item == null) continue;
            string id = item.GetComponent<KPrefabID>().PrefabTag.Name;
            if (id == "Algae") algae += item.GetComponent<PrimaryElement>().Mass;
            if (id == CultureIds.Residue) residue += item.GetComponent<PrimaryElement>().Mass;
        }
        __result = algae >= 40f && residue >= 2f;
    }
}

// Recheck at the native transaction boundary. If another producer took the
// reserved room, return the unprocessed ingredients and keep the order queued.
[HarmonyPatch(typeof(ComplexFabricator), "CompleteWorkingOrder")]
internal static class SugarCommit
{
    private static readonly System.Action<ComplexFabricator> Cancel =
        AccessTools.MethodDelegate<System.Action<ComplexFabricator>>(AccessTools.Method(typeof(ComplexFabricator), "CancelWorkingOrder"));

    private static bool Prefix(ComplexFabricator __instance, ref bool ___queueDirty)
    {
        if (!AlgaeProcessing.IsSugar(__instance.CurrentWorkingOrder) ||
            CultureSafety.FitsSugar(__instance.outStorage)) return true;
        Cancel(__instance);
        ___queueDirty = true;
        return false;
    }
}
