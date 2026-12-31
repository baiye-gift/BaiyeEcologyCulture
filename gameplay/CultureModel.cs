using System;

namespace Baiye.EcologyCulture;

public static class CultureModel
{
	public const double Capacity = 20.0;

	public const double SeedKg = 0.05;

	public const double BatchKg = 4.0;

	public const double InoculationKg = 2.0;

	public const double InoculationSeconds = 120.0;

	public const double CarbonPerKg = 0.02;

	public const double WaterPerKg = 1.96;

	public const double NutrientPerKg = 0.02;

	public const double OxygenPerKg = 1.0;

	public const double OrganicPerKg = 0.8;

	public const double BasicWaterPerKg = 0.2;

	public static double Reserve(CulturePolicy p)
	{
		return p switch
		{
			CulturePolicy.Oxygen => 14,
			CulturePolicy.Food => 8,
			_ => 12,
		};
	}

	public static double Threshold(CulturePolicy p)
	{
		return Reserve(p) + 4.0;
	}

	public static double MaxRate(CultureSpecies species)
	{
		return species switch
		{
			CultureSpecies.Spirulina => 0.003,
			CultureSpecies.Green => 0.16,
			_ => 0.004,
		};
	}

	public static double MinTemperature(CultureSpecies species)
	{
		return species switch
		{
			CultureSpecies.Spirulina => 20,
			CultureSpecies.Green => 10,
			_ => 15,
		};
	}

	public static double MaxTemperature(CultureSpecies species, CultureTrait trait)
	{
		return species switch
		{
			CultureSpecies.Spirulina => 38,
			CultureSpecies.Green => 40,
			_ => 42,
		};
	}

	public static double EdibleFraction(CultureSpecies species, CultureTrait trait)
	{
		return species switch
		{
			CultureSpecies.Spirulina => 0.8,
			CultureSpecies.Green => 1.0,
			_ => 0.65,
		};
	}

	public static double OperatingWatts(CultureState s)
	{
		return s.Stage == CultureStage.Grow && s.Policy == CulturePolicy.Oxygen ? 240 : 120;
	}

	public static CultureState RetireBreeding(CultureState state)
	{
		CultureState cultureState = state.Copy();
		cultureState.Trait = (cultureState.TargetTrait = CultureTrait.Base);
		cultureState.KeepSample = false;
		if (cultureState.Policy == CulturePolicy.Preserve) cultureState.Policy = CulturePolicy.Oxygen;
		cultureState.HeatExposure = (cultureState.DimExposure = (cultureState.FastExposure = (cultureState.NutritionExposure = 0.0)));
		if (cultureState.Stage == CultureStage.SaveSample)
		{
			cultureState.Stage = CultureStage.Recover;
		}
		return cultureState;
	}

	public static CultureDelta Step(CultureState state, CultureInput input, double seconds, bool funded)
	{
		state = RetireBreeding(state);
		CultureDelta cultureDelta = StepCore(state, input, seconds, funded);
		if (funded && seconds > 0.0 && !double.IsNaN(seconds) && !double.IsInfinity(seconds) && cultureDelta.Block == CultureBlock.ProductFull && state.Stage == CultureStage.Grow && state.Health > 0.1)
		{
			CultureBlock cultureBlock = MaintenanceCondition(state, input);
			cultureDelta = new CultureDelta
			{
				Next = state.Copy(),
				Block = ((cultureBlock == CultureBlock.None) ? CultureBlock.ProductFull : cultureBlock),
				Watts = 30.0,
				Worked = (cultureBlock == CultureBlock.None),
				Maintaining = (cultureBlock == CultureBlock.None)
			};
		}
		if (cultureDelta.Worked && input.MaxWatts + 1E-06 < cultureDelta.Watts)
		{
			return new CultureDelta
			{
				Next = state.Copy(),
				Block = CultureBlock.Power,
				Watts = cultureDelta.Watts
			};
		}
		return cultureDelta;
	}

	public static CultureBlock MaintenanceCondition(CultureState state, CultureInput input)
	{
		if (state.Health <= 0.1)
		{
			return CultureBlock.Dead;
		}
		if (input.TemperatureC < MinTemperature(state.Species) || input.TemperatureC > MaxTemperature(state.Species, state.Trait))
		{
			return CultureBlock.Temperature;
		}
		if (input.Water + input.SaltWater * 0.93 <= 0.001)
		{
			return CultureBlock.Water;
		}
		if (input.Organic <= 0.001)
		{
			return CultureBlock.Nutrient;
		}
		return CultureBlock.None;
	}

	private static CultureDelta StepCore(CultureState state, CultureInput input, double seconds, bool funded)
	{
		CultureDelta cultureDelta = new CultureDelta
		{
			Next = state.Copy(),
			ProductSpecies = state.Species,
			SampleSpecies = state.Species,
			SampleTrait = state.Trait,
			Watts = OperatingWatts(state)
		};
		if (!funded || seconds <= 0.0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
		{
			cultureDelta.Block = CultureBlock.Power;
			return cultureDelta;
		}
		if (input.WaterRoom > 1E-07 && input.LegacyWater > 1E-07)
		{
			cultureDelta.ReclaimWater = (cultureDelta.ReturnedWater = Math.Min(10.0 * seconds, Math.Min(input.WaterRoom, input.LegacyWater)));
			cultureDelta.Worked = true;
			return cultureDelta;
		}
		if (input.WaterRoom > 1E-07 && input.LegacySaltWater > 1E-07 && input.ProductRoom > 1E-07)
		{
			cultureDelta.ReclaimSaltWater = Math.Min(10.0 * seconds, Math.Min(input.LegacySaltWater, Math.Min(input.WaterRoom / 0.93, input.ProductRoom / 0.07)));
			cultureDelta.ReturnedWater = cultureDelta.ReclaimSaltWater * 0.93;
			cultureDelta.Salt = cultureDelta.ReclaimSaltWater * 0.07;
			cultureDelta.Worked = true;
			return cultureDelta;
		}
		if (state.Stage == CultureStage.Recover)
		{
			double num = Math.Min(state.LiveKg, Math.Max(0.0, input.ProductRoom));
			if (state.LiveKg > 1E-07 && num <= 1E-07)
			{
				return Block(cultureDelta, CultureBlock.ProductFull);
			}
			cultureDelta.LiveTaken = num;
			if (state.Health <= 0.1 || !state.RecoveryEdible)
			{
				cultureDelta.Residue = num;
			}
			else
			{
				cultureDelta.Product = num * EdibleFraction(state.Species, state.Trait) * state.Health;
				cultureDelta.Residue = num - cultureDelta.Product;
			}
			cultureDelta.Next.LiveKg -= num;
			if (cultureDelta.Next.LiveKg <= 1E-07)
			{
				cultureDelta.Next.LiveKg = 0.0;
				cultureDelta.Next.Stage = CultureStage.Drain;
			}
			cultureDelta.Worked = true;
			return cultureDelta;
		}
		if (state.Stage == CultureStage.Drain)
		{
			if (input.SaltWater > 1E-07)
			{
				if (input.ProductRoom <= 1E-07)
				{
					return Block(cultureDelta, CultureBlock.ProductFull);
				}
				cultureDelta.SaltWater = Math.Min(10.0 * seconds, Math.Min(input.SaltWater, input.ProductRoom / 0.07));
				cultureDelta.ReturnedWater = cultureDelta.SaltWater * 0.93;
				cultureDelta.Salt = cultureDelta.SaltWater * 0.07;
				cultureDelta.Worked = true;
				return cultureDelta;
			}
			cultureDelta.Next.Stage = CultureStage.Clean;
			cultureDelta.Next.Seconds = 0.0;
			cultureDelta.Worked = true;
			return cultureDelta;
		}
		if (state.Stage == CultureStage.Clean)
		{
			double num2 = Math.Min(seconds, Math.Max(0.0, 30.0 - state.Seconds));
			if (input.Water + 1E-08 < 0.6)
			{
				return Block(cultureDelta, CultureBlock.Water);
			}
			cultureDelta.Next.Seconds += num2;
			cultureDelta.Worked = true;
			if (cultureDelta.Next.Seconds >= 29.9999999)
			{
				cultureDelta.Next.Species = state.TargetSpecies;
				cultureDelta.Next.Trait = state.TargetTrait;
				cultureDelta.Next.Stage = CultureStage.Inoculate;
				cultureDelta.Next.Seconds = 0.0;
				cultureDelta.Next.Health = 1.0;
				cultureDelta.Next.LastStress = CultureBlock.None;
				cultureDelta.Next.HeatExposure = (cultureDelta.Next.DimExposure = (cultureDelta.Next.FastExposure = (cultureDelta.Next.NutritionExposure = 0.0)));
			}
			return cultureDelta;
		}
		if (state.Health <= 0.1)
		{
			return Block(cultureDelta, CultureBlock.Dead);
		}
		if (input.TemperatureC < MinTemperature(state.Species) || input.TemperatureC > MaxTemperature(state.Species, state.Trait))
		{
			return Block(cultureDelta, CultureBlock.Temperature);
		}
		bool growing = state.Stage == CultureStage.Grow;
		if (growing)
		{
			var condition = MaintenanceCondition(state,input);
			if (condition != CultureBlock.None) return Block(cultureDelta,condition);
			if (input.ProductRoom + 1e-7 < BatchKg) return Block(cultureDelta,CultureBlock.ProductFull);
			if (Ready(state)) return Harvest(cultureDelta);
		}

		double wanted = growing ? BasicRate(state.Species,state.Policy)*state.Health*seconds
			: Math.Min(InoculationKg-state.LiveKg, InoculationKg/InoculationSeconds*seconds);
		double water = input.Water + input.SaltWater * 0.93;
		if (water <= 1e-8) return Block(cultureDelta,CultureBlock.Water);
		if (input.Organic <= 1e-8) return Block(cultureDelta,CultureBlock.Nutrient);
		double val = Math.Min(wanted,Math.Min(water/BasicWaterPerKg,input.Organic/OrganicPerKg));
		double val2 = growing ? Math.Min(val * (state.Policy == CulturePolicy.Oxygen ? 1 : .5),
			Capacity-state.LiveKg-val) : 0;
		val2 = Math.Max(0,Math.Min(val2,Math.Min(input.CO2/CarbonPerKg,input.OxygenRoom/OxygenPerKg)));
		val2 = Math.Min(val2, Math.Max(0,water-val*BasicWaterPerKg)/WaterPerKg);
		double num7 = 0.02;
		val2 = Math.Min(val2, Math.Max(0.0, input.Fertilizer + (input.Organic - val * 0.8) * 0.2) / num7);
		double num8 = 0.0;
		double num9 = val2;
		GrowthLedger(cultureDelta, state, input, val, val2, num7);
		if (cultureDelta.Salt + cultureDelta.Residue <= input.ProductRoom + 1E-10)
		{
			num8 = val2;
		}
		else
		{
			for (int i = 0; i < 32; i++)
			{
				double num10 = (num8 + num9) / 2.0;
				GrowthLedger(cultureDelta, state, input, val, num10, num7);
				if (cultureDelta.Salt + cultureDelta.Residue <= input.ProductRoom + 1E-10)
				{
					num8 = num10;
				}
				else
				{
					num9 = num10;
				}
			}
		}
		GrowthLedger(cultureDelta, state, input, val, num8, num7);
		if (cultureDelta.Salt + cultureDelta.Residue > input.ProductRoom + 1E-08)
		{
			return Block(new CultureDelta
			{
				Next = state.Copy(),
				Watts = cultureDelta.Watts
			}, CultureBlock.ProductFull);
		}
		cultureDelta.LiveAdded = val + num8;
		cultureDelta.PhotoGain = num8;
		cultureDelta.Next.LiveKg += cultureDelta.LiveAdded;
		if (growing && Ready(cultureDelta.Next) &&
			input.ProductRoom+1e-7 >= BatchKg+cultureDelta.Salt+cultureDelta.Residue)
			return Harvest(cultureDelta);
		cultureDelta.Worked = true;
		if (state.Stage == CultureStage.Inoculate && cultureDelta.Next.LiveKg >= 1.9999999)
		{
			cultureDelta.Next.Stage = CultureStage.Grow;
			cultureDelta.Next.Switching = false;
			cultureDelta.Next.Seconds = 0.0;
		}
		return cultureDelta;
	}

	public static double BasicRate(CultureSpecies species, CulturePolicy policy)
	{
		if (policy == CulturePolicy.Oxygen) return MaxRate(species);
		return species switch {
			CultureSpecies.Green => .14,
			CultureSpecies.Spirulina => 25d/6000,
			_ => 220d/39000
		};
	}

	public static bool Ready(CultureState s) => s.Stage == CultureStage.Grow &&
		s.Health > .1 && s.LiveKg + 1e-7 >= Threshold(s.Policy);

	private static CultureDelta Harvest(CultureDelta d)
	{
		d.LiveTaken = BatchKg;
		d.Product = BatchKg*EdibleFraction(d.Next.Species,d.Next.Trait)*d.Next.Health;
		d.Residue += BatchKg-d.Product;
		d.Next.LiveKg -= BatchKg;
		d.Worked = true;
		return d;
	}

	private static void GrowthLedger(CultureDelta d, CultureState state, CultureInput input, double basic, double photo, double minerals)
	{
		double num = basic * 0.2 + photo * 1.96;
		d.Water = (d.SaltWater = 0.0);
		if (state.Species == CultureSpecies.Saline)
		{
			d.SaltWater = Math.Min(input.SaltWater, num / 0.93);
			d.Water = Math.Max(0.0, num - d.SaltWater * 0.93);
		}
		else
		{
			d.Water = Math.Min(input.Water, num);
			d.SaltWater = Math.Max(0.0, num - d.Water) / 0.93;
		}
		d.Salt = d.SaltWater * 0.07;
		d.Fertilizer = Math.Min(input.Fertilizer, photo * minerals);
		double num2 = Math.Max(0.0, photo * minerals - d.Fertilizer) / 0.2;
		d.Organic = basic * 0.8 + num2;
		d.Residue = num2 * 0.8 + photo * (minerals - 0.02);
		d.CO2 = photo * 0.02;
		d.Oxygen = photo * 1.0;
	}

	private static CultureDelta Block(CultureDelta delta, CultureBlock block)
	{
		delta.Block = block;
		return delta;
	}

	public static CultureState RequestSwitch(CultureState state, CultureSpecies species, CultureTrait trait, bool keep)
	{
		CultureState cultureState = state.Copy();
		if (state.Switching || (state.Species == species && state.Trait == trait && state.Stage == CultureStage.Grow && state.Health > 0.1))
		{
			return cultureState;
		}
		cultureState.TargetSpecies = species;
		cultureState.TargetTrait = CultureTrait.Base;
		cultureState.Switching = true;
		cultureState.KeepSample = false;
		cultureState.RecoveryEdible = state.Stage == CultureStage.Grow && state.Health > 0.1;
		cultureState.Stage = CultureStage.Recover;
		cultureState.Seconds = 0.0;
		return cultureState;
	}

	public static CultureState RequestBaseRestart(CultureState state)
	{
		CultureState cultureState = state.Copy();
		cultureState.TargetSpecies = ((state.Switching || state.Stage == CultureStage.Inoculate) ? state.TargetSpecies : state.Species);
		cultureState.TargetTrait = CultureTrait.Base;
		cultureState.Switching = true;
		cultureState.KeepSample = false;
		cultureState.RecoveryEdible = state.Health > 0.1 && (state.Stage == CultureStage.Grow || (state.Switching && state.RecoveryEdible && (state.Stage == CultureStage.SaveSample || state.Stage == CultureStage.Recover)));
		cultureState.Stage = CultureStage.Recover;
		cultureState.Seconds = 0.0;
		return cultureState;
	}

	public static bool CanSample(CultureState state, CultureTrait trait)
	{
		return false;
	}

	public static double Exposure(CultureState state, CultureTrait trait)
	{
		return 0.0;
	}

	public static CultureDelta SampleCulture(CultureState state, CultureTrait trait, double room)
	{
		return new CultureDelta
		{
			Next = RetireBreeding(state),
			Block = CultureBlock.SampleFull
		};
	}

	public static CultureState ObserveTick(CultureState state, CultureInput input, double seconds,
		bool operational, bool paid, bool maintaining, ref bool started)
	{
		bool sample = started || paid;
		started = true;
		return sample ? Observe(state, input, seconds, operational && paid, maintaining) : state;
	}

	public static CultureState Observe(CultureState state, CultureInput input, double seconds, bool operational, bool maintaining = false)
	{
		CultureState cultureState = RetireBreeding(state);
		if (seconds <= 0.0 || state.Stage != CultureStage.Grow || state.Health <= 0.1)
		{
			return cultureState;
		}
		CultureBlock cultureBlock = MaintenanceCondition(state, input);
		bool flag = operational && cultureBlock == CultureBlock.None;
		if (!flag)
		{
			cultureState.LastStress = ((cultureBlock == CultureBlock.None) ? CultureBlock.Power : cultureBlock);
		}
		cultureState.Health = Math.Max(0.0, Math.Min(1.0, state.Health + ((!flag) ? ((0.0 - seconds) / 2400.0) : (maintaining ? 0.0 : (seconds / 600.0)))));
		return cultureState;
	}
}
