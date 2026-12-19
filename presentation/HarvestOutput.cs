using HarmonyLib;
using UnityEngine;

namespace Baiye.EcologyCulture.Presentation
{
    // The shipped gameplay assembly accumulates each tag into its own stored
    // item. Leave the remainder there so normal saves and deconstruction own it.
    [HarmonyPatch(typeof(CultureOutput), "Due")]
    internal static class HarvestOutput
    {
        private static readonly Tag Paste = new Tag(CultureIds.Food[0]);
        private static readonly Tag Leaves = new Tag(CultureIds.Food[1]);

        internal static float Density(Tag tag) =>
            tag == Paste ? CultureIds.Calories[0] : tag == Leaves ? CultureIds.Calories[1] : 0f;

        private static void Postfix(GameObject item, ref bool __result)
        {
            if (!__result) return;
            float density = Density(item.GetComponent<KPrefabID>().PrefabTag);
            if (density > 0f)
                __result = CalorieBatch.ReadyKg(item.GetComponent<PrimaryElement>().Mass, density) > 0f;
        }
    }

    [HarmonyPatch(typeof(CultureOutput), "Drop")]
    internal static class HarvestPortion
    {
        private static bool Prefix(Storage store, GameObject item, Vector3 position)
        {
            Tag tag = item.GetComponent<KPrefabID>().PrefabTag;
            float density = HarvestOutput.Density(tag);
            if (density <= 0f) return true;
            float mass = item.GetComponent<PrimaryElement>().Mass;
            float ready = CalorieBatch.ReadyKg(mass, density);
            if (ready <= 0f) return false;
            if (ready == mass) return true;
            // Let the native splitter transfer temperature, freshness and germs.
            // Use the same output cell the mod checked for obstructions.
            var origin = Grid.CellToPosCCC(Grid.PosToCell(store), Grid.SceneLayer.Ore);
            store.DropSome(tag, ready, offset: position - origin, doDiseaseTransfer: false);
            return false;
        }
    }
}
