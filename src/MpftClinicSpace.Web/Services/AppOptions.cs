namespace MpftClinicSpace.Web.Services;

public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Public base URL of the site, used to build links in emails.</summary>
    public string BaseUrl { get; set; } = "https://localhost:7180";
}
