using System;
using System.Globalization;

namespace GungeonLegacy
{
    internal static class Scaling
    {
        internal static float Income(float value) { return Bound(value,.1f,10,1); }
        internal static float Prices(float value) { return Bound(value,.25f,10,1); }
        internal static float Effect(float value) { return Bound(value,.25f,5,1); }
        internal static float Seconds(float value) { return Bound(value,1,10,3); }

        private static float Bound(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
            return Math.Max(min,Math.Min(max,value));
        }

        internal static float Number(string text, float fallback)
        {
            float number;
            return float.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out number) &&
                !float.IsNaN(number) && !float.IsInfinity(number) ? number : fallback;
        }

        internal static string Hud(string value)
        {
            if (string.Equals(value,"Always",StringComparison.OrdinalIgnoreCase)) return "Always";
            if (string.Equals(value,"Hidden",StringComparison.OrdinalIgnoreCase)) return "Hidden";
            return "Rewards";
        }

        internal static long Price(Upgrade upgrade, int rank, float value)
        {
            return Math.Max(1L,(long)Math.Round(upgrade.Cost(rank) * (double)Prices(value),MidpointRounding.ToEven));
        }
    }
}
