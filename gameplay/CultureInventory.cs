using System;
using System.Collections.Generic;
using System.Linq;

namespace Baiye.EcologyCulture;

public static class CultureInventory
{
	public static bool IsFood(string id)
	{
		return Array.IndexOf(CultureIds.Food, id) >= 0;
	}

	public static bool IsLegacySample(string id)
	{
		return id?.StartsWith("BaiyeCultureSample", StringComparison.Ordinal) ?? false;
	}

	public static Tag Category(string id)
	{
		if (!IsFood(id))
		{
			if (!IsLegacySample(id))
			{
				return Tag.Invalid;
			}
			return GameTags.Compostable;
		}
		return GameTags.Edible;
	}

	public static HashSet<Tag> NormalizeTags(string id, IEnumerable<Tag> tags)
	{
		HashSet<Tag> hashSet = new HashSet<Tag>(tags);
		Tag category = Category(id);
		if (!category.IsValid)
		{
			return hashSet;
		}
		hashSet.RemoveWhere((Tag t) => t != category && (GameTags.AllCategories.Contains(t) || GameTags.IgnoredMaterialCategories.Contains(t)));
		hashSet.Add(category);
		return hashSet;
	}

	public static void Configure(KPrefabID prefab)
	{
		string name = prefab.PrefabTag.Name;
		Tag tag = Category(name);
		if (!tag.IsValid)
		{
			return;
		}
		prefab.InitializeTags();
		HashSet<Tag> hashSet = NormalizeTags(name, prefab.Tags);
		Tag[] array = prefab.Tags.ToArray();
		foreach (Tag tag2 in array)
		{
			if (!hashSet.Contains(tag2))
			{
				prefab.RemoveTag(tag2);
			}
		}
		foreach (Tag item in hashSet)
		{
			if (!prefab.HasTag(item))
			{
				prefab.AddTag(item);
			}
		}
		prefab.AddTag(tag, serialize: true);
	}

	public static void RepairDiscovery(DiscoveredResources discovered, string id)
	{
		Tag tag = new Tag(id);
		Tag tag2 = Category(id);
		if (!tag2.IsValid || !discovered.IsDiscovered(tag))
		{
			return;
		}
		foreach (Tag allCategory in GameTags.AllCategories)
		{
			if (allCategory != tag2 && discovered.TryGetDiscoveredResourcesFromTag(allCategory, out var resources))
			{
				resources.Remove(tag);
			}
		}
		foreach (Tag ignoredMaterialCategory in GameTags.IgnoredMaterialCategories)
		{
			if (ignoredMaterialCategory != tag2 && discovered.TryGetDiscoveredResourcesFromTag(ignoredMaterialCategory, out var resources2))
			{
				resources2.Remove(tag);
			}
		}
		discovered.Discover(tag, tag2);
	}
}
