using System.Globalization;

namespace TestForge.PlayWrightCore.Helpers
{
    public static class CurrencyFormatter
    {
        /// <summary>
        /// Formats a currency value using the given culture's number format
        /// but with the symbol resolved from <paramref name="currencyCode"/>.
        /// Mirrors the behaviour of currency-utils.ts / Intl.NumberFormat.
        /// </summary>
        /// <example>
        /// CurrencyFormatter.Format(1234.56m, "en-GB", "EUR") → "€1,234.56"
        /// </example>
        public static string Format(decimal value, string cultureCode, string currencyCode)
        {
            var culture = (CultureInfo)new CultureInfo(cultureCode).Clone();
            culture.NumberFormat.CurrencySymbol = GetCurrencySymbol(currencyCode);

            return value.ToString("C2", culture)
                        .Replace("\u00A0", " "); // normalize non-breaking space
        }

        private static string GetCurrencySymbol(string currencyCode)
        {
            var match = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Select(c => new { Culture = c, Region = TryGetRegion(c) })
                .FirstOrDefault(x => x.Region?.ISOCurrencySymbol == currencyCode);

            return match?.Region?.CurrencySymbol ?? currencyCode; // fallback to code
        }

        private static RegionInfo? TryGetRegion(CultureInfo culture)
        {
            try
            {
                return new RegionInfo(culture.Name);
            }
            catch
            {
                return null;
            }
        }
    }
}
