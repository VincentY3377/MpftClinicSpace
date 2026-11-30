using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Security;

/// <summary>Role names used in [Authorize] attributes. Kept in step with <see cref="UserRole"/>.</summary>
public static class Roles
{
    public const string Requester = nameof(UserRole.Requester);
    public const string Administrator = nameof(UserRole.Administrator);
}
