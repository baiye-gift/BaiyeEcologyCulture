using KSerialization;

namespace Baiye.EcologyCulture;

[SerializationConfig(MemberSerialization.OptIn)]
public sealed class CultureSampling : Workable
{
	[Serialize]
	public bool Requested;

	[Serialize]
	private CultureTrait trait;

	[Serialize]
	private float remaining = 30f;

	public void Cancel()
	{
		Requested = false;
		trait = CultureTrait.Base;
		remaining = 30f;
	}

	protected override void OnSpawn()
	{
		base.OnSpawn();
		Cancel();
	}
}
