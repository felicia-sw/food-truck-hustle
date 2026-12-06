using System.Globalization;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Indonesian Rupiah (IDR) currency formatter.
    /// Provides compact labels (Rp30rb, Rp600rb, Rp1,5jt) for HUD/quick tags
    /// and full dot-separated labels (Rp600.000, Rp1.500.000) for menus, receipts, and history.
    /// </summary>
    public static class CurrencyFormatter
    {
        static readonly CultureInfo IdCulture = new CultureInfo("id-ID");

        public static string FormatFull(int amount)
        {
            string sign = amount < 0 ? "-" : string.Empty;
            int abs = Mathf.Abs(amount);
            return $"{sign}Rp{abs.ToString("N0", IdCulture)}";
        }

        public static string FormatSignedFull(int amount)
        {
            if (amount > 0) return "+" + FormatFull(amount);
            return FormatFull(amount);
        }

        public static string FormatCompact(int amount)
        {
            string sign = amount < 0 ? "-" : string.Empty;
            int abs = Mathf.Abs(amount);

            if (abs >= 1_000_000)
            {
                float jt = abs / 1_000_000f;
                string num = jt.ToString("0.##", IdCulture);
                return $"{sign}Rp{num}jt";
            }

            if (abs >= 1_000)
            {
                float rb = abs / 1_000f;
                string num = rb.ToString("0.#", IdCulture);
                return $"{sign}Rp{num}rb";
            }

            return $"{sign}Rp{abs}";
        }

        public static string FormatSignedCompact(int amount)
        {
            if (amount > 0) return "+" + FormatCompact(amount);
            return FormatCompact(amount);
        }
    }
}
