namespace Baiye.EcologyCulture;

public static class CultureOutputPolicy
{
	public const double ByproductBatchKg = 5.0;

	public static bool ByproductDue(double kg, bool manual)
	{
		if (kg > 1E-07)
		{
			if (!manual)
			{
				return kg + 1E-07 >= 5.0;
			}
			return true;
		}
		return false;
	}

	public static bool FoodDue(double kg)
	{
		return kg > 1E-07;
	}
}
