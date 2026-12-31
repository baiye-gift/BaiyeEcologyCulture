using System.Collections.Generic;
using HarmonyLib;

namespace Baiye.EcologyCulture;

[HarmonyPatch(typeof(CookingStationConfig), "ConfigureBuildingTemplate")]
internal static class CultureRecipes
{
	private static void Postfix()
	{
		Register();
	}

	internal static void Register()
	{
		AlgaeProcessing.RegisterKitchen();
		Add("MicrobeMusher", 2, new string[2]
		{
			CultureIds.Food[0],
			"Water"
		}, new float[2] { 1f, 0.5f }, 1.5f);
		Add("CookingStation", 3, new string[2]
		{
			CultureIds.Food[0],
			"ColdWheatSeed"
		}, new float[2] { 1f, 0.25f }, 1.25f);
		Add("CookingStation", 4, new string[1] { CultureIds.Food[1] }, new float[1] { 1f }, 1f);
		Add("GourmetCookingStation", 5, new string[3]
		{
			"FriedMushroom",
			CultureIds.Food[1],
			CultureIds.Food[0]
		}, new float[3] { 1f, 0.5f, 0.25f }, 1.75f);
		Add("GourmetCookingStation", 6, new string[3]
		{
			"Tofu",
			CultureIds.Food[0],
			CultureIds.Food[1]
		}, new float[3] { 1f, 0.5f, 0.25f }, 1.75f);
		Add("MicrobeMusher", 7, new string[3]
		{
			CultureIds.Food[0],
			CultureIds.Food[1],
			"Water"
		}, new float[3] { 0.5f, 0.5f, 0.5f }, 1.5f);
		Add("CookingStation", 8, new string[2]
		{
			CultureIds.Food[1],
			"ColdWheatSeed"
		}, new float[2] { 1f, 0.25f }, 1.25f);
		Add("GourmetCookingStation", 9, new string[3]
		{
			"FriedMushroom",
			CultureIds.Food[0],
			CultureIds.Food[1]
		}, new float[3] { 1f, 0.5f, 0.5f }, 2f);
	}

	private static void Add(string kitchen, int food, string[] names, float[] masses, float output)
	{
		ComplexRecipe.RecipeElement[] array = new ComplexRecipe.RecipeElement[names.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new ComplexRecipe.RecipeElement(new Tag(names[i]), masses[i]);
		}
		ComplexRecipe.RecipeElement.TemperatureOperation temperatureOperation = ((!(kitchen == "MicrobeMusher")) ? ComplexRecipe.RecipeElement.TemperatureOperation.Heated : ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature);
		ComplexRecipe.RecipeElement[] array2 = new ComplexRecipe.RecipeElement[1]
		{
			new ComplexRecipe.RecipeElement(new Tag(CultureIds.Food[food]), output, temperatureOperation)
		};
		string id = ComplexRecipeManager.MakeRecipeID(kitchen, array, array2);
		if (ComplexRecipeManager.Get().GetRecipe(id) == null)
		{
			new ComplexRecipe(id, array, array2)
			{
				time = 40f,
				nameDisplay = ComplexRecipe.RecipeNameDisplay.Result,
				description = CultureIds.Text("将培养仓的藻类烹制成食物。", "Cook cultivated algae."),
				fabricators = new List<Tag>
				{
					new Tag(kitchen)
				}
			};
		}
	}
}
