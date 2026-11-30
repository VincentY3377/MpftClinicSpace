using System.Globalization;

namespace MpftClinicSpace.Web.Infrastructure;

/// <summary>Consistent UK date formatting for pages and emails.</summary>
public static class DateDisplay
{
    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Formats a UK local date and time, for example "Mon 1 Dec 2026, 09:30".</summary>
    public static string Format(DateTime ukLocal) => ukLocal.ToString("ddd d MMM yyyy, HH:mm", UkCulture);

    /// <summary>Converts a UTC timestamp to UK time and formats it.</summary>
    public static string FormatUtc(DateTime utc) => Format(UkTime.FromUtc(utc));

    public static string FormatUtc(DateTime? utc) => utc.HasValue ? FormatUtc(utc.Value) : string.Empty;
}
