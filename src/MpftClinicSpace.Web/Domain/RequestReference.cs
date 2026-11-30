using System.Globalization;

namespace MpftClinicSpace.Web.Domain;

/// <summary>
/// Formats the human-friendly request reference shown to users (for example CSR-000042).
/// The reference is derived from the primary key rather than stored separately.
/// </summary>
public static class RequestReference
{
    private const string Prefix = "CSR-";

    public static string Format(int id) => $"{Prefix}{id.ToString("D6", CultureInfo.InvariantCulture)}";

    /// <summary>Accepts "CSR-000042", "csr-42" or "42".</summary>
    public static bool TryParse(string? text, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var value = text.Trim();
        if (value.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            value = value[Prefix.Length..];
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
    }
}
