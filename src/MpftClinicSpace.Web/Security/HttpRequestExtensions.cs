namespace MpftClinicSpace.Web.Security;

public static class HttpRequestExtensions
{
    /// <summary>True for JSON API routes, which should get status codes rather than redirects or HTML pages.</summary>
    public static bool IsApiRequest(this HttpRequest request) => request.Path.StartsWithSegments("/api");
}
