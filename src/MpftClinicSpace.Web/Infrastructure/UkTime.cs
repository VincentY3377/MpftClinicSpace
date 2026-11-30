namespace MpftClinicSpace.Web.Infrastructure;

/// <summary>
/// Converts between UTC and UK local time. Audit timestamps are stored in UTC; requested
/// booking times are stored as the UK wall-clock time the requester entered.
/// </summary>
public static class UkTime
{
    // IANA id; supported on Windows as well as Linux since .NET 6.
    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    public static DateTime FromUtc(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateTime Now(TimeProvider time) => FromUtc(time.GetUtcNow().UtcDateTime);
}
