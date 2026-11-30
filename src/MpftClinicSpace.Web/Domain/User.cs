namespace MpftClinicSpace.Web.Domain;

public class User
{
    public int Id { get; set; }

    /// <summary>Always stored trimmed and lower case. See <see cref="NormaliseUsername"/>.</summary>
    public string Username { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Salted PBKDF2 hash produced by ASP.NET Core's <c>PasswordHasher&lt;User&gt;</c>.
    /// The plain-text password is never stored.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public ICollection<ClinicalSpaceRequest> Requests { get; set; } = new List<ClinicalSpaceRequest>();

    public static string NormaliseUsername(string username) => username.Trim().ToLowerInvariant();
}
