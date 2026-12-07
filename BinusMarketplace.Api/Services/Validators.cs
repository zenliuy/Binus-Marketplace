using System.Globalization;
using System.Text.RegularExpressions;

namespace BinusMarketplace.Api.Services;

public static class Validators
{
    private static readonly Regex Digits = new(@"^\d+$", RegexOptions.Compiled);
    private static readonly Regex PriceRegex = new(@"^\d+(\.\d+)?$", RegexOptions.Compiled);

    public static bool IsDigitsOnly(string? s) => !string.IsNullOrEmpty(s) && Digits.IsMatch(s);

    public static bool TryParsePrice(string? s, out decimal price)
    {
        price = 0;
        if (string.IsNullOrWhiteSpace(s) || !PriceRegex.IsMatch(s.Trim())) return false;
        return decimal.TryParse(s.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price);
    }

    /// <summary>Tanggal lahir format yyyy-MM-dd; tidak boleh masa depan dan minimal 13 tahun.</summary>
    public static string? ValidateBirthDate(string? raw, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(raw)) return "Tanggal lahir wajib diisi";
        if (!DateOnly.TryParseExact(raw.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            return "Format tanggal lahir tidak valid";

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)); // WIB
        if (date > today) return "Tanggal lahir tidak boleh di masa depan";

        var age = today.Year - date.Year;
        if (date > today.AddYears(-age)) age--;
        if (age < 13) return "Usia minimal pendaftar adalah 13 tahun";
        return null;
    }
}
