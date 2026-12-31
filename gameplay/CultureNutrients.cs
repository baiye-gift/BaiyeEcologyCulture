namespace Baiye.EcologyCulture;

public static class CultureNutrients
{
	public static readonly Tag Tag = new Tag("BaiyeCultureOrganicMedium");

	public static bool Accepts(Tag id)
	{
		if (!(id == SimHashes.SlimeMold.CreateTag()))
		{
			return id == SimHashes.ToxicSand.CreateTag();
		}
		return true;
	}
}
