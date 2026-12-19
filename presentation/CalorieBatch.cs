namespace Baiye.EcologyCulture.Presentation
{
    internal static class CalorieBatch
    {
        internal static float ReadyKg(float kg,float kcalPerKg)
        {
            if (!(kg > 0) || !(kcalPerKg > 0)) return 0;
            // Compare in the same float mass units used by PrimaryElement.
            // For example, 2.6f is slightly below 2.6 in double precision.
            double batches = System.Math.Floor((double)kg * kcalPerKg / 50);
            float next = (float)((batches + 1) * 50 / kcalPerKg);
            return next <= kg ? next : (float)(batches * 50 / kcalPerKg);
        }
    }
}
