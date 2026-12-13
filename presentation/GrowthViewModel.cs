using System;

namespace Baiye.EcologyCulture.Presentation
{
    // Display only. The original model still owns all growth/harvest decisions.
    public static class GrowthViewModel
    {
        public static float Position(double liveKg,double harvestThreshold)
        {
            if(double.IsNaN(liveKg)||liveKg<=0||harvestThreshold<=0)return 0;
            // StandardLerp returns p unchanged; the paused native controller
            // selects floor(p*51 + .001). Frames 0/1 are transparent, frame 2
            // is the first visible inoculum; frame 50 is mature.
            return (float)(Math.Max(2.01,1+49*Math.Min(1,liveKg/harvestThreshold))/51);
        }
    }
}
