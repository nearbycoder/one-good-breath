using System; using System.Globalization;
namespace OGB.Rules
{
    /// <summary>Numbers as people like to read them: 1,234 then 12.3k, 4.56M, B, T, then aa, ab and so on.</summary>
    public static class Num
    {
        static readonly string[] Suffix = { "", "k", "M", "B", "T" };
        public static string Short(double v)
        {
            if (double.IsNaN(v)) return "0"; if (double.IsInfinity(v)) return v > 0 ? "lots" : "-lots";
            if (v < 0) return "-" + Short(-v);
            var c = CultureInfo.InvariantCulture;
            if (v < 10 && v != Math.Floor(v)) return (Math.Floor(v * 10) / 10).ToString("0.#", c);
            if (v < 10000) return Math.Floor(v).ToString("#,0", c);
            int e = 0; while (v >= 999.5 && e < 700) { v /= 1000; e++; }
            string s = e < Suffix.Length ? Suffix[e] : "" + (char)('a' + (e - Suffix.Length) / 26 % 26) + (char)('a' + (e - Suffix.Length) % 26);
            return v.ToString(v < 9.995 ? "0.00" : v < 99.95 ? "0.0" : "0", c) + s;
        }
        /// <summary>A length of time in words: 45 s, 3 min, 2 h 10 min.</summary>
        public static string Time(double s)
        {
            if (!(s > 0)) return "0 s"; if (s < 60) return Math.Ceiling(s) + " s"; if (s < 3600) return Math.Round(s / 60) + " min";
            double m = Math.Round(s / 60); return Math.Floor(m / 60) + " h" + (m % 60 > 0 ? " " + m % 60 + " min" : "");
        }
        internal static float Clamp01(float v) => v > 0 ? v < 1 ? v : 1 : 0;   // NaN becomes 0
        internal static double Clamp01(double v) => v > 0 ? v < 1 ? v : 1 : 0;
        internal static float Clamp(float v, float a, float b) => v > a ? v < b ? v : b : a;
        internal static float Lerp(float a, float b, float t) => a + (b - a) * t;
        internal static float Smooth(float a, float b, float x) { x = Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        internal static bool Fine(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
