using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Services;

public sealed class UserService(
    ClinicSpaceDbContext db,
    IPasswordHasher<User> passwordHasher,
    ILogger<UserService> logger) : IUserService
{
    // Verified against when the username does not exist, so a failed sign-in takes
    // roughly the same time either way and does not reveal which usernames are valid.
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString());

    public async Task<User?> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var normalised = User.NormaliseUsername(username);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Username == normalised, cancellationToken);

        if (user is null || !user.IsActive)
        {
            passwordHasher.VerifyHashedPassword(DummyUser, DummyHash, password);
            logger.LogWarning("Failed sign-in attempt: unknown or inactive account.");
            return null;
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Failed sign-in attempt for user {UserId}: incorrect password.", user.Id);
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            // The hashing algorithm has been strengthened since this hash was created.
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            await db.SaveChangesAsync(cancellationToken);
        }

        return user;
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, cancellationToken);
}
