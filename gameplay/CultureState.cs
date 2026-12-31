using KSerialization;

namespace Baiye.EcologyCulture;

[SerializationConfig(MemberSerialization.OptOut)]
public sealed class CultureState
{
	public CultureSpecies Species;

	public CultureSpecies TargetSpecies;

	public CultureTrait Trait;

	public CultureTrait TargetTrait;

	public CulturePolicy Policy;

	public CultureStage Stage;

	public bool Switching;

	public bool KeepSample;

	public bool RecoveryEdible = true;

	public CultureBlock LastStress;

	public double Health = 1.0;

	public double LiveKg;

	public double Seconds;

	public double HeatExposure;

	public double DimExposure;

	public double FastExposure;

	public double NutritionExposure;

	public CultureState Copy()
	{
		return (CultureState)MemberwiseClone();
	}
}
