namespace Baiye.EcologyCulture;

public sealed class CultureDelta
{
	public CultureState Next;

	public CultureBlock Block;

	public double Water;

	public double SaltWater;

	public double CO2;

	public double Fertilizer;

	public double Organic;

	public double Oxygen;

	public double LiveAdded;

	public double LiveTaken;

	public double Product;

	public double Salt;

	public double Residue;

	public double SampleMade;

	public double SampleTaken;

	public double DrainWater;

	public double DrainSaltWater;

	public double ReclaimWater;

	public double ReclaimSaltWater;

	public double ReturnedWater;

	public double PhotoGain;

	public CultureSpecies ProductSpecies;

	public CultureSpecies SampleSpecies;

	public CultureTrait SampleTrait;

	public bool Worked;

	public bool Maintaining;

	public double Watts;

	public double Inputs => Water + SaltWater + CO2 + Fertilizer + Organic + LiveTaken + SampleTaken + ReclaimWater + ReclaimSaltWater;

	public double Outputs => Oxygen + LiveAdded + Product + Salt + Residue + SampleMade + DrainWater + DrainSaltWater + ReturnedWater;
}
