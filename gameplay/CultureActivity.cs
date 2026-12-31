namespace Baiye.EcologyCulture;

public sealed class CultureActivity
{
	public double LastWork { get; private set; } = double.NegativeInfinity;

	public double LastPhoto { get; private set; } = double.NegativeInfinity;

	public int HarvestSequence { get; private set; }

	public bool Maintaining { get; private set; }

	public void Committed(CultureStage before, CultureDelta delta, double now)
	{
		if (delta.Worked)
		{
			LastWork = now;
			Maintaining = delta.Maintaining;
			if (delta.PhotoGain > 1E-09)
			{
				LastPhoto = now;
			}
			if (before == CultureStage.Grow && delta.LiveTaken >= 3.9999999)
			{
				HarvestSequence++;
			}
		}
	}

	public bool Running(double now, bool enabled)
	{
		if (enabled)
		{
			return now - LastWork <= 0.45;
		}
		return false;
	}

	public CultureMode Mode(CultureState state, double now, bool enabled, bool oxygenFull)
	{
		if (!Running(now, enabled) || state.Stage != CultureStage.Grow)
		{
			return CultureMode.Idle;
		}
		if (Maintaining)
		{
			return CultureMode.BufferMaintenance;
		}
		if (oxygenFull)
		{
			return CultureMode.OxygenBlocked;
		}
		if (!(now - LastPhoto <= 0.45))
		{
			return CultureMode.Organic;
		}
		return CultureMode.Photosynthetic;
	}

	public static string Loop(CultureState state, bool maintaining = false)
	{
		if (maintaining)
		{
			return "preserving_loop";
		}
		if (state.Stage == CultureStage.Drain || state.Stage == CultureStage.Clean)
		{
			return "cleaning_loop";
		}
		if (state.Stage == CultureStage.Recover || state.Stage == CultureStage.SaveSample)
		{
			return "recovery_loop";
		}
		if (state.Stage == CultureStage.Inoculate)
		{
			return "inoculating_loop";
		}
		return "working_loop";
	}
}
