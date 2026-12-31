using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace Baiye.EcologyCulture;

[SerializationConfig(MemberSerialization.OptIn)]
public sealed class CultureOutput : KMonoBehaviour, ISim200ms, ISaveLoadable
{
	[Serialize]
	private bool productsRequested;

	[Serialize]
	private bool upgraded;

	[Serialize]
	private bool manualRequested;

	private Storage water;
	private Storage products;

	private Storage samples;

	private Storage import;

	private static readonly HashSet<Tag> HarvestTags = new HashSet<Tag>
	{
		new Tag(CultureIds.Product(CultureSpecies.Green)),
		new Tag(CultureIds.Product(CultureSpecies.Spirulina)),
		new Tag(CultureIds.Product(CultureSpecies.Saline))
	};

	private static readonly CellOffset[] OutputOffsets = new CellOffset[5]
	{
		new CellOffset(-1, 0),
		new CellOffset(2, 0),
		new CellOffset(0, 0),
		new CellOffset(-2, 0),
		new CellOffset(3, 0)
	};

	public bool Blocked { get; private set; }

	public bool HasStock
	{
		get
		{
			if (products != null)
			{
				if (!((double)products.ExactMassStored() > 1E-07) && !((double)samples.ExactMassStored() > 1E-07))
				{
					return (double)import.ExactMassStored() > 1E-07;
				}
				return true;
			}
			return false;
		}
	}

	protected override void OnSpawn()
	{
		base.OnSpawn();
		Storage[] components = GetComponents<Storage>();
		water = components[0];
		products = components[4];
		samples = components[7];
		import = components[8];
		productsRequested = false;
		upgraded = true;
		TryOutput();
	}

	public void Request()
	{
		manualRequested = true;
		TryOutput();
	}

	public void Committed(CultureStage before, CultureDelta delta)
	{
		TryOutput();
	}

	public void Sim200ms(float dt)
	{
		TryOutput();
	}

	private bool Due(GameObject item)
	{
		if (item == null)
		{
			return false;
		}
		Tag prefabTag = item.GetComponent<KPrefabID>().PrefabTag;
		double kg = products.GetMassAvailable(prefabTag);
		if (!HarvestTags.Contains(prefabTag))
		{
			return CultureOutputPolicy.ByproductDue(kg, manualRequested);
		}
		return CultureOutputPolicy.FoodDue(kg);
	}

	private static bool Foreign(GameObject item)
	{
		if (item == null) return false;
		var pe = item.GetComponent<PrimaryElement>();
		return pe != null && pe.Mass > 0 && !CultureSafety.Accepts(pe.ElementID);
	}

	public bool HasForeignLiquid => water != null && water.items.Exists(Foreign);

	private void TryOutput()
	{
		if (products == null)
		{
			return;
		}
		Blocked = false;
		bool flag = HasForeignLiquid || (double)samples.ExactMassStored() > 1E-07 || (double)import.ExactMassStored() > 1E-07;
		int num = 0;
		while (!flag && num < products.items.Count)
		{
			flag = Due(products.items[num]);
			num++;
		}
		if (!flag)
		{
			manualRequested = false;
			return;
		}
		int num2 = OutputCell();
		if (num2 == Grid.InvalidCell)
		{
			Blocked = true;
			return;
		}
		Vector3 position = Grid.CellToPosCCC(num2, Grid.SceneLayer.Ore);
		// Release legacy contaminants as sealed items without touching usable water.
		for (int i = water.items.Count - 1; i >= 0; --i)
			if (Foreign(water.items[i])) Drop(water, water.items[i], position);
		for (int num3 = products.items.Count - 1; num3 >= 0; num3--)
		{
			GameObject gameObject = products.items[num3];
			if (Due(gameObject))
			{
				Tag prefabTag = gameObject.GetComponent<KPrefabID>().PrefabTag;
				Pickupable component = gameObject.GetComponent<Pickupable>();
				for (int num4 = products.items.Count - 1; num4 >= 0; num4--)
				{
					GameObject gameObject2 = products.items[num4];
					if (!(gameObject2 == null) && !(gameObject2 == gameObject) && !(gameObject2.GetComponent<KPrefabID>().PrefabTag != prefabTag))
					{
						if (component != null && component.TryAbsorb(gameObject2.GetComponent<Pickupable>(), hide_effects: true))
						{
							products.items.Remove(gameObject2);
						}
						else
						{
							Drop(products, gameObject2, position);
						}
					}
				}
				Drop(products, gameObject, position);
				num3 = Math.Min(num3, products.items.Count);
			}
		}
		if ((double)samples.ExactMassStored() > 1E-07)
		{
			samples.DropAll(position, vent_gas: false, dump_liquid: false, default(Vector3), do_disease_transfer: false);
		}
		if ((double)import.ExactMassStored() > 1E-07)
		{
			import.DropAll(position, vent_gas: false, dump_liquid: false, default(Vector3), do_disease_transfer: false);
		}
		manualRequested = false;
	}

	private static void Drop(Storage store, GameObject item, Vector3 position)
	{
		store.Drop(item, do_disease_transfer: false);
		item.transform.SetPosition(position);
	}

	private int OutputCell()
	{
		int num = Grid.PosToCell(this);
		CellOffset[] outputOffsets = OutputOffsets;
		foreach (CellOffset offset in outputOffsets)
		{
			int num2 = Grid.OffsetCell(num, offset);
			if (Grid.IsValidCell(num2) && !Grid.Solid[num2] && Grid.WorldIdx[num2] == Grid.WorldIdx[num])
			{
				return num2;
			}
		}
		return Grid.InvalidCell;
	}
}
