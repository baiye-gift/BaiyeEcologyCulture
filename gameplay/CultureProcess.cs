using System;
using System.Collections.Generic;
using KSerialization;
using Klei;
using UnityEngine;

namespace Baiye.EcologyCulture;

[SerializationConfig(MemberSerialization.OptIn)]
public sealed partial class CultureProcess : KMonoBehaviour, ISim200ms, ISaveLoadable
{
	[Serialize]
	public CultureState State = new CultureState();

	[Serialize]
	private CultureSpecies selectedSpecies;

	[Serialize]
	private CultureTrait selectedTrait;

	[Serialize]
	private bool keepSample = true;

	[Serialize]
	private bool usePollutedDirt;

	[Serialize]
	private bool showDetails;

	[Serialize]
	private bool showAdvanced;

	[Serialize]
	private CultureTrait sampleTrait;

	[Serialize]
	private bool breedingRetired;

	private Storage[] stores;

	private Operational operational;

	private EnergyConsumer energy;

	private ConduitConsumer[] consumers;

	private ManualDeliveryKG sampleDelivery;

	private ManualDeliveryKG mediumDelivery;

	private bool observationStarted;

	private CultureBlock block;

	private float lastWork = float.NegativeInfinity;

	private double bucketOxygen;

	private double bucketProduct;

	private double bucketTime;

	private double averageOxygen;

	private double averageProduct;

	private bool spawned;

	private Guid statusHandle;

	private Guid healthHandle;

	private Guid carbonHandle;

	private int alertSeverity = -1;

	private int healthEpisode;

	private Notification healthNotification;

	private CultureOutput output;

	public CultureActivity Activity { get; } = new CultureActivity();

	public float LastWorkTime => lastWork;

	public Storage Live => stores[3];

	public Storage Products => stores[4];

	public bool Operational
	{
		get
		{
			if (operational != null)
			{
				return operational.IsOperational;
			}
			return false;
		}
	}

	public CultureSpecies SelectedSpecies => selectedSpecies;

	public CultureTrait SelectedTrait => selectedTrait;

	public bool KeepSample => keepSample;

	public bool UsePollutedDirt => usePollutedDirt;

	public bool ShowDetails => showDetails;

	public bool ShowAdvanced => showAdvanced;

	public CultureTrait SampleTrait => CultureTrait.Base;

	public bool NeedsChange
	{
		get
		{
			if (!State.Switching)
			{
				return State.Species != selectedSpecies;
			}
			return false;
		}
	}

	public bool Inactive => State.Health <= 0.1;

	public bool CanReturnToBase
	{
		get
		{
			if (State.TargetTrait != CultureTrait.Base)
			{
				if (!State.Switching)
				{
					return State.Stage == CultureStage.Inoculate;
				}
				return true;
			}
			return false;
		}
	}

	public CultureOutput Output => output;

	public bool SampleRequested => false;

	protected override void OnSpawn()
	{
		base.OnSpawn();
		stores = GetComponents<Storage>();
		operational = GetComponent<Operational>();
		energy = GetComponent<EnergyConsumer>();
		consumers = GetComponents<ConduitConsumer>();
		ManualDeliveryKG[] components = GetComponents<ManualDeliveryKG>();
		mediumDelivery = Array.Find(components, (ManualDeliveryKG d) => d.DebugStorage == stores[2]);
		sampleDelivery = Array.Find(components, (ManualDeliveryKG d) => d.DebugStorage == stores[8]);

		output = GetComponent<CultureOutput>();
		if (State == null)
		{
			State = new CultureState();
		}
		if (!Enum.IsDefined(typeof(CultureSpecies), State.Species) || !Enum.IsDefined(typeof(CultureTrait), State.Trait) || !Enum.IsDefined(typeof(CultureStage), State.Stage))
		{
			throw new InvalidOperationException("Unsupported saved culture state; refusing to rename inventory.");
		}
		bool notifyUpgrade = breedingRetired && State.Policy == CulturePolicy.Preserve;
		if (loadedChamber && !gasMigrated) checkExistingPipe = true;
		bool num = !breedingRetired && (State.Trait != CultureTrait.Base || State.TargetTrait != CultureTrait.Base);
		State = CultureModel.RetireBreeding(State);
		selectedTrait = (sampleTrait = CultureTrait.Base);
		keepSample = (showAdvanced = (showDetails = false));
		GetComponent<CultureSampling>()?.Cancel();
		sampleDelivery?.Pause(pause: true, "Breeding retired");
		breedingRetired = true;
		if (State.Switching)
		{
			selectedSpecies = State.TargetSpecies;
		}
		RestoreLimits();
		SyncLive();
		spawned = true;
		ports = GetComponent<CultureSecondaryEndpoints>();
		if (checkExistingPipe && Pipe != null) isolated = true;
		if (isolated && Pipe != null) WatchPipe(Pipe);
		observationStarted = workedSinceTick = false;
		if (notifyUpgrade)
			GetComponent<Notifier>().Add(new Notification(CultureIds.Text("原保种仓已转为供氧优先", "Culture policy updated"), NotificationType.Neutral,
				(List<Notification> _, object data) => CultureIds.Text("已启用仓自动生产并采收，最高 240 W。请检查电网与补料。","Enabled chambers harvest automatically. Check power (240 W) and supplies.")));
		if (num)
		{
			float temperature = GetComponent<PrimaryElement>().Temperature - 273.15f;
			GetComponent<Notifier>().Add(new Notification(CultureIds.Text("生态仓已取消育种，恢复普通培养参数", "Breeding retired; standard culture parameters restored"), NotificationType.Neutral, (List<Notification> _, object data) => CultureIds.Text("母株与健康保留。当前温度 ", "Biomass and health retained. Current temperature ") + temperature.ToString("0.0") + "°C · " + CultureIds.Text("适温 ", "Range ") + CultureModel.MinTemperature(State.Species) + "–" + CultureModel.MaxTemperature(State.Species, CultureTrait.Base) + "°C · " + CultureModel.OperatingWatts(State) + " W"));
		}
		statusHandle = Status("STATE", Summary, ProblemDetail);
		healthHandle = Status("HEALTH", Progress, delegate
		{
			string[] obj = new string[13]
			{
				CultureIds.Text("母株保留 ", "Mother reserve "),
				CultureModel.Reserve(State.Policy).ToString("0"),
				" kg · ",
				CultureIds.Text("当前生物量 ", "Live biomass "),
				BaiyeUnits.Mass(State.LiveKg),
				"\n",
				Inventory(),
				"\n",
				CultureIds.Text("近 5 秒实际产物 / 净氧气：", "Actual product / net oxygen over last 5 s: "),
				null,
				null,
				null,
				null
			};
			double kgPerSecond = averageProduct * 1.0;
			obj[9] = BaiyeUnits.Rate(kgPerSecond);
			obj[10] = " / ";
			kgPerSecond = averageOxygen * 1.0;
			obj[11] = BaiyeUnits.Rate(kgPerSecond);
			obj[12] = "";
			return string.Concat(obj);
		});
		carbonHandle = Status("CARBON", CarbonSummary, ProblemDetail);
		UpdateInputs();
	}

	private void RestoreLimits()
	{
		for (int i = 0; i < stores.Length && i < CultureConfig.StorageLimits.Length; i++)
		{
			stores[i].capacityKg = CultureConfig.StorageLimits[i];
			Storage obj = stores[i];
			int showInUI;
			switch (i)
			{
			case 6:
			case 7:
			case 8:
				showInUI = (((double)stores[i].ExactMassStored() > 1E-07) ? 1 : 0);
				break;
			default:
				showInUI = 0;
				break;
			case 0:
			case 2:
			case 3:
			case 4:
				showInUI = 1;
				break;
			}
			obj.showInUI = (byte)showInUI != 0;
			stores[i].allowUIItemRemoval = i == 0 || i == 1 || i == 2 || i == 4 || i == 7 || i == 8;
		}
		stores[2].capacityKg = 20f + (float)Mass(2, "Fertilizer");
	}

	private Guid Status(string id, Func<string> name, Func<string> detail, int severity = 0)
	{
		StatusItem statusItem = new StatusItem("BAIYE_CULTURE_" + id, "{NAME}", "{DETAIL}", "", (severity > 0) ? StatusItem.IconType.Exclamation : StatusItem.IconType.Info, (severity > 1) ? NotificationType.Bad : ((severity > 0) ? NotificationType.BadMinor : NotificationType.Neutral), allow_multiples: false, OverlayModes.None.ID, 129022, severity > 0);
		statusItem.resolveStringCallback = (string text, object data) => text.Replace("{NAME}", name()).Replace("{DETAIL}", detail());
		return GetComponent<KSelectable>().AddStatusItem(statusItem, this);
	}

	private void SyncLive()
	{
		// Keep sub-float growth in the serialized model while the physical stack matches.
		float mass = stores[3].GetMassAvailable(new Tag(CultureIds.Live(State.Species)));
		if ((float)State.LiveKg != mass) State.LiveKg = mass;
	}

	private CultureInput Snapshot(float watts = 240f)
	{
		SyncLive();
		return new CultureInput
		{
			Water = Mass(0, "Water"),
			SaltWater = Mass(0, "SaltWater"),
			CO2 = Mass(1, "CarbonDioxide"),
			Fertilizer = Mass(2, "Fertilizer"),
			Organic = Mass(2, "SlimeMold") + Mass(2, "ToxicSand"),
			OxygenRoom = Room(5),
			ProductRoom = Room(4),
			SampleRoom = Room(7),
			DrainRoom = Room(6),
			WaterRoom = Room(0),
			LegacyWater = Mass(6, "Water"),
			LegacySaltWater = Mass(6, "SaltWater"),
			ImportSample = 0.0,
			TemperatureC = (double)GetComponent<PrimaryElement>().Temperature - 273.15,
			MaxWatts = watts
		};
	}

	private double Mass(int store, string id)
	{
		return stores[store].GetMassAvailable(new Tag(id));
	}

	private double Room(int store)
	{
		return Math.Max(0.0, (double)CultureConfig.StorageLimits[store] + ((store == 2) ? Mass(2, "Fertilizer") : 0.0) - (double)stores[store].ExactMassStored());
	}

	public void Sim200ms(float dt)
	{
		if (spawned)
		{
			RestoreLimits();
			CheckPipe();
			ApplyQueue();
			UpdateInputs();
			CultureInput input = Snapshot();
			State = CultureModel.ObserveTick(State, input, dt, Operational, workedSinceTick, Activity.Maintaining, ref observationStarted);
			workedSinceTick = false;
			CultureDelta cultureDelta = CultureModel.Step(State, input, 0.2, Operational);
			energy.BaseWattageRating = (float)cultureDelta.Watts;
			if (!cultureDelta.Worked || cultureDelta.Maintaining || State.Stage != CultureStage.Grow ||
				cultureDelta.LiveAdded <= 0 || input.OxygenRoom <= 1e-7) StopAmbient();
			block = cultureDelta.Block;
			operational.SetActive(Operational && cultureDelta.Worked);
			bucketTime += dt;
			intakeWindow += dt;
			if (bucketTime >= 5.0)
			{
				averageOxygen = bucketOxygen / bucketTime;
				averageGrowth = growthSum / bucketTime;
				averageIntake = intakeSum / intakeWindow;
				intakeWindow = 0;
				averageWater = waterSum/bucketTime;
				averageOrganic = organicSum/bucketTime;
				waterSum = organicSum = 0;
				averageUse = useSum / bucketTime;
				growthSum = intakeSum = useSum = 0;
				statisticsReady = true;
				averageProduct = bucketProduct / bucketTime;
				bucketTime = (bucketOxygen = (bucketProduct = 0.0));
			}
			RefreshAlerts();
		}
	}

	private void RefreshAlerts()
	{
		int num = ((Inactive && !State.Switching) ? 2 : ((block != CultureBlock.None || output.Blocked || (State.Stage == CultureStage.Grow && State.Health < 0.8)) ? 1 : 0));
		if (num != alertSeverity)
		{
			alertSeverity = num;
			GetComponent<KSelectable>().RemoveStatusItem(statusHandle);
			statusHandle = Status("STATE", Summary, ProblemDetail, num);
		}
		int num2 = ((State.Stage == CultureStage.Grow) ? (Inactive ? 2 : ((State.Health < 0.8) ? 1 : 0)) : 0);
		if (num2 == 0)
		{
			if (State.Health >= 0.9 || State.Switching)
			{
				healthEpisode = 0;
				GetComponent<Notifier>().Remove(healthNotification);
				healthNotification = null;
			}
		}
		else if (num2 > healthEpisode)
		{
			healthEpisode = num2;
			Notifier component = GetComponent<Notifier>();
			component.Remove(healthNotification);
			healthNotification = new Notification(CultureIds.Text((num2 == 2) ? "生态培养物已失活" : "生态培养物健康下降", (num2 == 2) ? "Culture is inactive" : "Culture health is declining"), (num2 == 2) ? NotificationType.Bad : NotificationType.BadMinor, (List<Notification> _, object data) => ProblemDetail(), null, expires: false);
			component.Add(healthNotification);
		}
	}

	internal void Settle(float watts, bool paid)
	{
		if (spawned && (!paid || !Operational)) StopAmbient();
		if (spawned && paid && Operational)
		{
			CultureStage stage = State.Stage;
			CultureDelta cultureDelta = CultureModel.Step(State, Snapshot(watts), 0.2, funded: true);
			block = cultureDelta.Block;
			if (cultureDelta.Worked && Math.Abs(watts - cultureDelta.Watts) < .001 && Commit(cultureDelta))
			{
				lastWork = GameClock.Instance.GetTime();
				workedSinceTick = true;
				paidWatts = watts;
				bucketOxygen += cultureDelta.Oxygen;
				if (stage == CultureStage.Grow)
				{
					growthSum += cultureDelta.LiveAdded;
					useSum += cultureDelta.CO2;
					waterSum += cultureDelta.Water + .93*cultureDelta.SaltWater;
					organicSum += cultureDelta.Organic;
					if (cultureDelta.LiveTaken >= 3.999999) lastHarvest = cultureDelta.Product;
				}
				Replenish(stage == CultureStage.Grow && cultureDelta.LiveAdded > 0 &&
					Room(5)>1e-7 && Room(4)>=4 && !CultureModel.Ready(State));
				bucketProduct += cultureDelta.Product;
				Activity.Committed(stage, cultureDelta, lastWork);
				output.Committed(stage, cultureDelta);
				StructureTemperatureComponents structureTemperatures = GameComps.StructureTemperatures;
				structureTemperatures?.ProduceEnergy(structureTemperatures.GetHandle(base.gameObject), watts * 0.2f / 1000f, "Culture lighting", 0.2f);
				operational.SetActive(Operational);
			}
			else
			{
				StopAmbient();
				operational.SetActive(value: false);
			}
		}
	}

	private void UpdateInputs()
	{
		bool flag = Room(0) > 1E-07;
		consumers[0].consumptionRate = (flag ? 10 : 0);
		consumers[0].capacityTag = GameTags.Any;
		bool flag2 = State.Stage == CultureStage.Grow || State.Stage == CultureStage.Inoculate;
		if (mediumDelivery.RequestedItemTag != CultureNutrients.Tag)
		{
			mediumDelivery.RequestedItemTag = CultureNutrients.Tag;
		}
		mediumDelivery.capacity = 20f;
		mediumDelivery.refillMass = 5f;
		mediumDelivery.MinimumMass = 1f;
		bool flag4 = flag2 && !Inactive && Room(2) > 1E-07;
		if (mediumDelivery.IsPaused == flag4)
		{
			mediumDelivery.Pause(!flag4, "Culture medium request");
		}
		if (sampleDelivery != null && !sampleDelivery.IsPaused)
		{
			sampleDelivery.Pause(pause: true, "Breeding retired");
		}
	}

	private bool Commit(CultureDelta d)
	{
		string id = CultureIds.Live(State.Species);
		string id2 = CultureIds.Sample(State.TargetSpecies, State.TargetTrait);
		if (Mass(0, "Water") + 1E-07 < d.Water || Mass(0, "SaltWater") + 1E-07 < d.SaltWater || Mass(1, "CarbonDioxide") + 1E-07 < d.CO2 || Mass(2, "Fertilizer") + 1E-07 < d.Fertilizer || Mass(2, "SlimeMold") + Mass(2, "ToxicSand") + 1E-07 < d.Organic || Mass(3, id) + 1E-07 < d.LiveTaken || Mass(8, id2) + 1E-07 < d.SampleTaken || Mass(6, "Water") + 1E-07 < d.ReclaimWater || Mass(6, "SaltWater") + 1E-07 < d.ReclaimSaltWater)
		{
			return false;
		}
		if (Room(4) + 1E-07 < d.Product + d.Residue + d.Salt || Room(5) + 1E-07 < d.Oxygen || Room(6) + 1E-07 < d.DrainWater + d.DrainSaltWater || Room(7) + 1E-07 < d.SampleMade)
		{
			return false;
		}
		if (Room(0) + d.Water + d.SaltWater + 1E-07 < d.ReturnedWater)
		{
			return false;
		}
		if (d.DrainWater > 0.0)
		{
			stores[0].TransferMass(stores[6], new Tag("Water"), (float)d.DrainWater);
		}
		if (d.DrainSaltWater > 0.0)
		{
			stores[0].TransferMass(stores[6], new Tag("SaltWater"), (float)d.DrainSaltWater);
		}
		if (d.ReclaimWater > 0.0)
		{
			stores[6].TransferMass(stores[0], new Tag("Water"), (float)d.ReclaimWater, flatten: true);
		}
		SimUtil.DiseaseInfo disease = SimUtil.DiseaseInfo.Invalid;
		double consumed = 0.0;
		double weightedTemp = 0.0;
		Debit(0, "Water", d.Water - d.DrainWater, ref disease, ref consumed, ref weightedTemp);
		Debit(0, "SaltWater", d.SaltWater - d.DrainSaltWater, ref disease, ref consumed, ref weightedTemp);
		Debit(1, "CarbonDioxide", d.CO2, ref disease, ref consumed, ref weightedTemp);
		Debit(2, "Fertilizer", d.Fertilizer, ref disease, ref consumed, ref weightedTemp);
		double num = Math.Min(d.Organic, Mass(2, "SlimeMold"));
		Debit(2, "SlimeMold", num, ref disease, ref consumed, ref weightedTemp);
		Debit(2, "ToxicSand", Math.Max(0.0, d.Organic - num), ref disease, ref consumed, ref weightedTemp);
		Debit(6, "SaltWater", d.ReclaimSaltWater, ref disease, ref consumed, ref weightedTemp);
		Debit(3, id, d.LiveTaken, ref disease, ref consumed, ref weightedTemp);
		Debit(8, id2, d.SampleTaken, ref disease, ref consumed, ref weightedTemp);
		float num2 = ((consumed > 0.0) ? ((float)(weightedTemp / consumed)) : GetComponent<PrimaryElement>().Temperature);
		double num3 = Math.Max(0.0, d.ReturnedWater - d.ReclaimWater);
		double num4 = d.Oxygen + d.LiveAdded + d.Product + d.Salt + d.Residue + d.SampleMade + num3;
		int remaining = disease.count;
		Add(3, CultureIds.Live(d.Next.Species), d.LiveAdded, num2, disease, num4, ref remaining);
		Add(4, CultureIds.Product(d.ProductSpecies), d.Product, num2, disease, num4, ref remaining);
		Add(4, "Salt", d.Salt, num2, disease, num4, ref remaining);
		Add(4, "BaiyeCultureResidue", d.Residue, num2, disease, num4, ref remaining);
		Add(7, CultureIds.Sample(d.SampleSpecies, d.SampleTrait), d.SampleMade, num2, disease, num4, ref remaining);
		if (num3 > 0.0)
		{
			int num5 = Math.Min(remaining, (int)Math.Round((double)disease.count * num3 / Math.Max(num4, 1E-20)));
			remaining -= num5;
			stores[0].AddLiquid(SimHashes.Water, (float)num3, num2, disease.idx, num5);
		}
		if (d.Oxygen > 0.0)
		{
			stores[5].AddGasChunk(SimHashes.Oxygen, (float)d.Oxygen, num2, disease.idx, remaining, keep_zero_mass: false);
		}
		else if (remaining > 0)
		{
			int num6 = ((!(num3 > 0.0)) ? ((d.SampleMade > 0.0) ? 7 : ((d.Product + d.Salt + d.Residue > 0.0) ? 4 : 3)) : 0);
			string text = ((num3 > 0.0) ? "Water" : ((d.SampleMade > 0.0) ? CultureIds.Sample(d.SampleSpecies, d.SampleTrait) : ((d.Residue > 0.0) ? "BaiyeCultureResidue" : ((d.Salt > 0.0) ? "Salt" : ((d.Product > 0.0) ? CultureIds.Product(d.ProductSpecies) : CultureIds.Live(d.Next.Species))))));
			stores[num6].FindFirst(new Tag(text))?.GetComponent<PrimaryElement>().AddDisease(disease.idx, remaining, "Culture rounding remainder");
		}
		State = d.Next;
		if (d.LiveAdded > 0)
		{
			var live = stores[3].FindFirst(new Tag(CultureIds.Live(State.Species)));
			if (live != null) {
				var pe = live.GetComponent<PrimaryElement>();
				float difference = (float)State.LiveKg-stores[3].GetMassAvailable(new Tag(CultureIds.Live(State.Species)));
				if (Math.Abs(difference) < .000005f && difference != 0) pe.Mass += difference;
			}
		}
		SyncLive();
		UpdateInputs();
		return true;
	}

	private void Debit(int index, string id, double kg, ref SimUtil.DiseaseInfo disease, ref double consumed, ref double weightedTemp)
	{
		if (!(kg <= 0.0))
		{
			stores[index].ConsumeAndGetDisease(new Tag(id), (float)kg, out var amount_consumed, out var disease_info, out var aggregate_temperature);
			disease = SimUtil.CalculateFinalDiseaseInfo(disease, disease_info);
			consumed += amount_consumed;
			weightedTemp += amount_consumed * aggregate_temperature;
		}
	}

	private void Add(int index, string id, double kg, float temp, SimUtil.DiseaseInfo disease, double total, ref int remaining)
	{
		if (!(kg <= 0.0))
		{
			int num = Math.Min(remaining, (int)Math.Round((double)disease.count * kg / Math.Max(total, 1E-20)));
			remaining -= num;
			GameObject gameObject = stores[index].FindFirst(new Tag(id));
			if (gameObject == null)
			{
				gameObject = Util.KInstantiate(Assets.GetPrefab(new Tag(id)), base.transform.position);
				PrimaryElement component = gameObject.GetComponent<PrimaryElement>();
				component.Mass = (float)kg;
				component.Temperature = temp;
				component.AddDisease(disease.idx, num, "Culture transaction");
				gameObject.SetActive(value: true);
				stores[index].Store(gameObject, hide_popups: true, block_events: false, do_disease_transfer: false);
			}
			else
			{
				PrimaryElement component2 = gameObject.GetComponent<PrimaryElement>();
				component2.Temperature = SimUtil.CalculateFinalTemperature(component2.Mass, component2.Temperature, (float)kg, temp);
				component2.Mass += (float)kg;
				component2.AddDisease(disease.idx, num, "Culture transaction");
				stores[index].Trigger(-1697596308, (object)gameObject);
			}
		}
	}

	internal bool FinishSample(CultureTrait trait)
	{
		return false;
	}

	internal bool CanSample(CultureTrait trait)
	{
		return false;
	}

	public void SelectPolicy(CulturePolicy policy)
	{
		if (!State.Switching && (policy == CulturePolicy.Food || policy == CulturePolicy.Oxygen))
		{
			queuedChange = false;
			queuedPolicy = CulturePolicy.Preserve;
			if (CultureModel.Ready(State))
			{
				if (policy != State.Policy) queuedPolicy = policy;
			}
			else SetPolicy(policy);
			Refresh();
		}
	}

	public void SelectSpecies(CultureSpecies species)
	{
		if (!State.Switching && Enum.IsDefined(typeof(CultureSpecies), species))
		{
			if (selectedSpecies != species)
			{
				selectedTrait = CultureTrait.Base;
			}
			selectedSpecies = species;
			Refresh();
		}
	}

	public void RestartBase()
	{
		ChangeCulture();
	}

	public void ChangeCulture()
	{
		if (!State.Switching)
		{
			CancelQueue();
			if (CultureModel.Ready(State))
			{
				queuedChange = true;
				queuedSpecies = selectedSpecies;
			}
			else BeginSwitch(selectedSpecies);
			Refresh();
		}
	}

	private void Refresh()
	{
		UpdateInputs();
		Game.Instance.userMenu.Refresh(base.gameObject);
	}

	public static string PolicyName(CulturePolicy policy)
	{
		return policy == CulturePolicy.Oxygen ? CultureIds.Text("供氧优先","Oxygen") : CultureIds.Text("食物优先","Food");
	}

	private string Summary()
	{
		if (block != CultureBlock.None)
		{
			return BlockName(block) + " · " + CultureIds.Species(State.Species);
		}
		string text = CultureIds.Text((new string[6] { "正在接种", "正在培养", "回收旧培养物", "回收旧培养物", "仓内过滤", "循环清洗" })[(int)State.Stage], State.Stage.ToString());
		return text + CultureIds.Species(State.Species) + " · " + Strategy(State.Policy);
	}

	private string Progress()
	{
		if (Inactive && !State.Switching)
		{
			return CultureIds.Text("健康 ", "Health ") + (State.Health * 100.0).ToString("0") + CultureIds.Text("% · 已失活，需重新接种", "% · inactive; restart required");
		}
		string text = CultureIds.Text("健康 ", "Health ") + (State.Health * 100.0).ToString("0") + "%";
		if (State.Stage == CultureStage.Inoculate)
		{
			return text + " · " + CultureIds.Text("接种 ", "Inoculation ") + BaiyeUnits.Mass(State.LiveKg) + " / 2 kg";
		}
		if (State.Stage == CultureStage.Clean)
		{
			return CultureIds.Text("循环清洗 ", "Recirculating wash ") + State.Seconds.ToString("0.#") + " / 30 s";
		}
		if (State.Switching)
		{
			return CultureIds.Text("完成回收和清洗后接种：", "Next inoculation after recovery: ") + CultureIds.Species(State.TargetSpecies);
		}
		string[] obj = new string[5]
		{
			text,
			" · ",
			CultureIds.Text("距采收还需增长 ", "Growth until harvest "),
			null,
			null
		};
		double kg = Math.Max(0.0, CultureModel.Threshold(State.Policy) - State.LiveKg);
		obj[3] = BaiyeUnits.Mass(kg);
		obj[4] = "";
		return string.Concat(obj);
	}

	private string CarbonSummary()
	{
		if (block != CultureBlock.None || output.Blocked)
		{
			return ProblemDetail();
		}
		return Activity.Mode(State, GameClock.Instance.GetTime(), Operational, Room(5) <= 1E-07) switch
		{
			CultureMode.BufferMaintenance => CultureIds.Text("产物暂存仓满 · 30 W 自动待机", "Output buffer full · 30 W standby"),
			CultureMode.Photosynthetic => CultureIds.Text("基础有机培养 + 光合增产中", "Organic culture + photosynthetic bonus active"),
			CultureMode.OxygenBlocked => CultureIds.Text("基础有机培养 · 氧缓存满，光合增产暂停", "Organic culture · oxygen buffer full, bonus paused"),
			CultureMode.Organic => CultureIds.Text("基础有机培养 · 气体净输出为零", "Organic culture · zero net gas output"),
			_ => CultureIds.Text("接种/换种使用有机培养基与水", "Inoculation/switching uses organic medium and water"),
		};
	}

	private string Inventory()
	{
		string[] array = new string[22];
		array[0] = CultureIds.Text("产物 ", "Products ");
		float num = stores[4].ExactMassStored();
		array[1] = BaiyeUnits.Mass(num);
		array[2] = " / 50 kg\n";
		array[3] = CultureIds.Text("水 / 盐水 ", "Water / salt water ");
		double kg = Mass(0, "Water");
		array[4] = BaiyeUnits.Mass(kg);
		array[5] = " / ";
		kg = Mass(0, "SaltWater");
		array[6] = BaiyeUnits.Mass(kg);
		array[7] = "（40 kg）\n";
		array[8] = CultureIds.Text("有机营养料 ", "Organic medium ");
		kg = Mass(2, "SlimeMold") + Mass(2, "ToxicSand");
		array[9] = BaiyeUnits.Mass(kg);
		array[10] = " / 20 kg\n";
		array[11] = CultureIds.Text("旧版肥料 ", "Legacy fertilizer ");
		kg = Mass(2, "Fertilizer");
		array[12] = BaiyeUnits.Mass(kg);
		array[13] = "\n";
		array[14] = CultureIds.Text("待回收旧液 ", "Legacy liquid awaiting recovery ");
		num = stores[6].ExactMassStored();
		array[15] = BaiyeUnits.Mass(num);
		array[16] = "\n";
		array[17] = CultureIds.Text("CO2 / O2 缓存 ", "CO2 / O2 buffer ");
		kg = Mass(1, "CarbonDioxide");
		array[18] = BaiyeUnits.Mass(kg);
		array[19] = " / ";
		num = stores[5].ExactMassStored();
		array[20] = BaiyeUnits.Mass(num);
		array[21] = "";
		return string.Concat(array);
	}

	private string BlockName(CultureBlock b)
	{
		if (b == CultureBlock.Temperature)
		{
			double num = (double)GetComponent<PrimaryElement>().Temperature - 273.15;
			return CultureIds.Text((num > CultureModel.MaxTemperature(State.Species, State.Trait)) ? "温度过高" : "温度过低", (num > CultureModel.MaxTemperature(State.Species, State.Trait)) ? "Too hot" : "Too cold");
		}
		return CultureIds.Text((new string[12]
		{
			"运行条件正常", "缺电或建筑已禁用", "缺少水或盐水", "CO2 增速暂停", "缺少有机营养料", "氧出口满，增速暂停", "产物仓满，请搬走产物", "样本仓满，请搬走样本", "旧液暂存仓满", "温度不适",
			"培养物失活，请重新接种", "等待对应特殊株样本"
		})[(int)b], b.ToString());
	}

	public string ProblemDetail()
	{
		if (Inactive && !State.Switching)
		{
			return CultureIds.Text("点击“清洗并重新接种”。失活前记录：", "Click Clean and restart culture. Last recorded stress: ") + ((State.LastStress == CultureBlock.None) ? CultureIds.Text("旧存档未记录，无法还原。", "not recorded in this old save.") : BlockName(State.LastStress));
		}
		if (output.Blocked && block == CultureBlock.None)
		{
			return CultureIds.Text("出料位置被实心格挡住；腾出建筑底部/两侧空间。库存保留。", "Solid cells block the output; clear space at the base/sides. Stock is retained.");
		}
		if (block == CultureBlock.ProductFull)
		{
			string text = CultureIds.Text("产物 ", "Products ");
			float num = stores[4].ExactMassStored();
			return text + BaiyeUnits.Mass(num) + " / 50 kg · " + CultureIds.Text("还需腾出 ", "Free another ") +
				BaiyeUnits.Mass(Math.Max(0,num+4-50)) + (Standby ? CultureIds.Text(" · 自动待机 30 W"," · Standby 30 W") : "");
		}
		if (block == CultureBlock.Water)
		{
			return CultureIds.Text("接入水/盐水；清洗需仓内至少 600 g 水。", "Supply water/salt water; cleaning needs 600 g stored water.");
		}
		if (block == CultureBlock.Nutrient)
		{
			return CultureIds.Text("等待 ", "Waiting for ") + CultureIds.Text("菌泥或污染土", "slime or polluted dirt") + CultureIds.Text("配送；检查资源、路径和复制人配送权限。", " delivery; check stock, reachability and delivery permissions.");
		}
		if (block == CultureBlock.Temperature)
		{
			return BlockName(block) + " · " + CultureIds.Text("适温 ", "Range ") + CultureModel.MinTemperature(State.Species).ToString("0") + "–" + CultureModel.MaxTemperature(State.Species, State.Trait).ToString("0") + "°C";
		}
		if (block == CultureBlock.SampleFull)
		{
			return CultureIds.Text("样本暂存仓满；点击排出暂存产物，并腾出出料位置。", "Sample buffer full; eject output and clear the outlet.");
		}
		if (block == CultureBlock.Power)
		{
			return CultureIds.Text("检查供电、自动化与启用状态。需 ", "Check power and automation. Requires ") + (State.Stage==CultureStage.Grow && Room(4)<4 ? 30 : CultureModel.OperatingWatts(State))+" W";
		}
		if (State.Stage == CultureStage.Grow && State.Health < 0.8)
		{
			return CultureIds.Text("培养物受损，最近记录：", "Culture stressed; last cause: ") + BlockName(State.LastStress);
		}
		return CultureIds.Text("自动批量出料；搬运到储物箱或冰箱。环境或管道 CO₂ 可选增产。", "Automatic batch output; transport to storage/fridge. Ambient or piped CO2 is optional.");
	}

	protected override void OnCleanUp()
	{
		spawned = false;
		StopAmbient();
		WatchPipe(null);
		GetComponent<Notifier>()?.Remove(healthNotification);
		Guid[] array = new Guid[3] { statusHandle, healthHandle, carbonHandle };
		foreach (Guid guid in array)
		{
			if (guid != Guid.Empty)
			{
				GetComponent<KSelectable>()?.RemoveStatusItem(guid);
			}
		}
		base.OnCleanUp();
	}
}
