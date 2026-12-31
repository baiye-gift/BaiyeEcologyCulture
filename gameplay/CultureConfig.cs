using System;
using System.Collections.Generic;
using TUNING;
using UnityEngine;

namespace Baiye.EcologyCulture;

public sealed class CultureConfig : IBuildingConfig
{
	public static readonly float[] StorageLimits = new float[9] { 40f, 5f, 20f, 20f, 50f, 5f, 40f, 0.5f, 0.1f };

	public override string[] GetRequiredDlcIds()
	{
		return DlcManager.EXPANSION1;
	}

	public override BuildingDef CreateBuildingDef()
	{
		BuildingDef buildingDef = BuildingTemplates.CreateBuildingDef("BaiyeCultureChamber", 4, 4, "baiye_culture_kanim", 100, 60f, new float[1] { 800f }, MATERIALS.REFINED_METALS, 373.15f, BuildLocationRule.OnFloor, BUILDINGS.DECOR.PENALTY.TIER1, NOISE_POLLUTION.NOISY.TIER1);
		buildingDef.RequiresPowerInput = true;
		buildingDef.EnergyConsumptionWhenActive = 240f;
		buildingDef.PowerInputOffset = new CellOffset(0, 1);
		buildingDef.Overheatable = false;
		buildingDef.InputConduitType = ConduitType.Liquid;
		buildingDef.UtilityInputOffset = new CellOffset(-1, 0);
		buildingDef.OutputConduitType = ConduitType.Gas;
		buildingDef.UtilityOutputOffset = new CellOffset(1, 0);
		buildingDef.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 1));
		buildingDef.AudioCategory = "HollowMetal";
		CultureCodex.Attach(buildingDef);
		return buildingDef;
	}

	public override void ConfigureBuildingTemplate(GameObject go, Tag prefabTag)
	{
		go.AddOrGet<Operational>();
		go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.IndustrialMachinery);
		Storage storage = Store(go, 40f, removable: false);
		Storage storage2 = Store(go, 5f, removable: false);
		Storage storage3 = Store(go, 20f, removable: false);
		Store(go, 20f, removable: false);
		Storage storage4 = Store(go, 50f, removable: true);
		Storage storage5 = Store(go, 5f, removable: false);
		Store(go, 40f, removable: false);
		Storage storage6 = Store(go, 0.5f, removable: true);
		Storage storage7 = Store(go, 0.1f, removable: false);
		bool flag = (storage7.allowUIItemRemoval = true);
		bool flag3 = (storage3.allowUIItemRemoval = flag);
		bool allowUIItemRemoval = (storage2.allowUIItemRemoval = flag3);
		storage.allowUIItemRemoval = allowUIItemRemoval;
		foreach (CultureSpecies value in Enum.GetValues(typeof(CultureSpecies)))
		{
			storage4.storageFilters.Add(new Tag(CultureIds.Product(value)));
			foreach (CultureTrait value2 in Enum.GetValues(typeof(CultureTrait)))
			{
				storage6.storageFilters.Add(new Tag(CultureIds.Sample(value, value2)));
			}
		}
		storage4.storageFilters.Add(new Tag("BaiyeCultureResidue"));
		storage4.storageFilters.Add(SimHashes.Salt.CreateTag());
		Consumer(go, storage, ConduitType.Liquid, secondary: false, GameTags.Any, 40f, 10f);
		ConduitDispenser conduitDispenser = go.AddComponent<ConduitDispenser>();
		conduitDispenser.conduitType = ConduitType.Gas;
		conduitDispenser.elementFilter = new SimHashes[1] { SimHashes.Oxygen };
		conduitDispenser.storage = storage5;
		conduitDispenser.alwaysDispense = true;
		Deliver(go, storage3, CultureNutrients.Tag, 20f, 5f);
		Deliver(go, storage7, new Tag(CultureIds.Sample(CultureSpecies.Green, CultureTrait.Base)), 0.05f, 0.05f);
		ManualDeliveryKG obj = go.GetComponents<ManualDeliveryKG>()[1];
		obj.ShowStatusItem = false;
		obj.Pause(pause: true, "Breeding retired");
		go.AddOrGet<CultureSecondaryEndpoints>();
		go.AddOrGet<CultureOutput>();
		go.AddOrGet<CultureProcess>();
		go.AddOrGet<CultureSampling>();
		go.AddOrGet<CultureVisuals>();
		go.AddOrGet<Notifier>();
		Prioritizable.AddRef(go);
	}

	private static Storage Store(GameObject go, float kg, bool removable)
	{
		Storage storage = go.AddComponent<Storage>();
		storage.capacityKg = kg;
		storage.showInUI = true;
		storage.allowItemRemoval = removable;
		storage.allowUIItemRemoval = removable;
		storage.storageFilters = new List<Tag>();
		storage.fetchCategory = Storage.FetchCategory.Building;
		storage.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
		return storage;
	}

	private static ConduitConsumer Consumer(GameObject go, Storage store, ConduitType type, bool secondary, Tag tag, float kg, float rate)
	{
		ConduitConsumer conduitConsumer = go.AddComponent<ConduitConsumer>();
		conduitConsumer.storage = store;
		conduitConsumer.conduitType = type;
		conduitConsumer.useSecondaryInput = secondary;
		conduitConsumer.capacityTag = tag;
		conduitConsumer.capacityKG = kg;
		conduitConsumer.consumptionRate = rate;
		conduitConsumer.alwaysConsume = true;
		conduitConsumer.forceAlwaysSatisfied = true;
		conduitConsumer.wrongElementResult = ConduitConsumer.WrongElementResult.Store;
		return conduitConsumer;
	}

	private static void Deliver(GameObject go, Storage storage, Tag tag, float kg, float refill)
	{
		ManualDeliveryKG manualDeliveryKG = go.AddComponent<ManualDeliveryKG>();
		manualDeliveryKG.SetStorage(storage);
		manualDeliveryKG.RequestedItemTag = tag;
		manualDeliveryKG.capacity = kg;
		manualDeliveryKG.refillMass = refill;
		manualDeliveryKG.MinimumMass = 0.01f;
		manualDeliveryKG.choreTypeIDHash = Db.Get().ChoreTypes.MachineFetch.IdHash;
	}

	public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
	{
		go.AddOrGet<CultureSecondaryEndpoints>();
	}

	public override void DoPostConfigureUnderConstruction(GameObject go)
	{
		go.AddOrGet<CultureSecondaryEndpoints>();
	}

	public override void DoPostConfigureComplete(GameObject go)
	{
		go.AddOrGet<LogicOperationalController>();
		go.AddOrGet<KBatchedAnimHeatPostProcessingEffect>();
	}
}
