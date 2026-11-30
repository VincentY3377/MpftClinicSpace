namespace MpftClinicSpace.Web.Security;

public static class RateLimitPolicies
{
    /// <summary>Limits sign-in attempts per client IP address to slow down password guessing.</summary>
    public const string Login = "login";
}
