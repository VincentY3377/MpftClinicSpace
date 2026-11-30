using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Data;

/// <summary>
/// Applies migrations and loads seed data. Runs at start-up in Development and Testing only;
/// in a live environment migrations would be applied by the release pipeline instead.
/// </summary>
public static class DbInitialiser
{
    public static async Task InitialiseAsync(IServiceProvider services, bool seedDemoUsers, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ClinicSpaceDbContext>();
        var environment = provider.GetRequiredService<IWebHostEnvironment>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DbInitialiser));

        
        if (db.Database.IsRelational())
        {
            // Real SQL Server: apply migrations
            if (!db.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "No EF Core migrations were found. Create the initial migration first: " +
                    "dotnet ef migrations add InitialCreate --project src/MpftClinicSpace.Web --output-dir Data/Migrations");
            }

            //runs migration files that exist in Data/Migrations
            await db.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            // In-memory provider used by the automated tests.
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        var seedFolder = Path.Combine(environment.ContentRootPath, "Data", "Seed");
        await SeedLocationsAsync(db, Path.Combine(seedFolder, "locations.json"), logger, cancellationToken);

        if (seedDemoUsers)
        {
            var hasher = provider.GetRequiredService<IPasswordHasher<User>>();
            var time = provider.GetRequiredService<TimeProvider>();
            await SeedDemoUsersAsync(db, Path.Combine(seedFolder, "users.json"), hasher, time, logger, cancellationToken);
        }
    }

    private static async Task SeedLocationsAsync(ClinicSpaceDbContext db, string path, ILogger logger, CancellationToken cancellationToken)
    {
        if (await db.Regions.AnyAsync(cancellationToken))
        {
            return;
        }

        if (!File.Exists(path))
        {
            logger.LogWarning("Location seed file not found at {Path}. No locations were loaded.", path);
            return;
        }

        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<LocationSeed>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            cancellationToken);

        if (seed?.Regions is not { Count: > 0 })
        {
            logger.LogWarning("Location seed file {Path} contained no regions.", path);
            return;
        }

        foreach (var regionSeed in seed.Regions)
        {
            var region = new Region { Name = regionSeed.Name.Trim() };
            foreach (var siteSeed in regionSeed.Sites)
            {
                var site = new Site { Name = siteSeed.Name.Trim() };
                foreach (var buildingName in siteSeed.Buildings)
                {
                    site.Buildings.Add(new Building { Name = buildingName.Trim() });
                }

                region.Sites.Add(site);
            }

            db.Regions.Add(region);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {RegionCount} regions from {Path}.", seed.Regions.Count, path);
    }

    /// <summary>
    /// Loads the demo users supplied with the exercise. Users sign in with their email address,
    /// which is stored (lower case) as the username. Passwords are hashed as they are loaded;
    /// the plain-text values exist only in the development seed file.
    /// </summary>
    private static async Task SeedDemoUsersAsync(
        ClinicSpaceDbContext db,
        string path,
        IPasswordHasher<User> hasher,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        if (!File.Exists(path))
        {
            logger.LogWarning("User seed file not found at {Path}. No users were loaded.", path);
            return;
        }

        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<UserSeedFile>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            cancellationToken);

        if (seed?.Users is not { Count: > 0 })
        {
            logger.LogWarning("User seed file {Path} contained no users.", path);
            return;
        }

        var nowUtc = time.GetUtcNow().UtcDateTime;
        foreach (var entry in seed.Users)
        {
            var user = new User
            {
                Username = User.NormaliseUsername(entry.Email),
                DisplayName = entry.Name.Trim(),
                Email = entry.Email.Trim(),
                Role = ParseRole(entry.Role),
                IsActive = true,
                CreatedAtUtc = nowUtc
            };
            user.PasswordHash = hasher.HashPassword(user, entry.Password);
            db.Users.Add(user);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {UserCount} demo users from {Path}.", seed.Users.Count, path);
    }

    /// <summary>The spreadsheet uses "Admin"; the application calls the role "Administrator".</summary>
    private static UserRole ParseRole(string role) => role.Trim().ToLowerInvariant() switch
    {
        "admin" or "administrator" => UserRole.Administrator,
        "requester" => UserRole.Requester,
        _ => throw new InvalidOperationException($"Unknown role '{role}' in the user seed file.")
    };

    private sealed class LocationSeed
    {
        public List<RegionSeed> Regions { get; set; } = [];
    }

    private sealed class RegionSeed
    {
        public string Name { get; set; } = string.Empty;

        public List<SiteSeed> Sites { get; set; } = [];
    }

    private sealed class SiteSeed
    {
        public string Name { get; set; } = string.Empty;

        public List<string> Buildings { get; set; } = [];
    }

    private sealed class UserSeedFile
    {
        public List<UserSeed> Users { get; set; } = [];
    }

    private sealed class UserSeed
    {
        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}
