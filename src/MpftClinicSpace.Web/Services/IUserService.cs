using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Services;

public interface IUserService
{
    /// <summary>Returns the user if the credentials are valid and the account is active; otherwise null.</summary>
    Task<User?> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
