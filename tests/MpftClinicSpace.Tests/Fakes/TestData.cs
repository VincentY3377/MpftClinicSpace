using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Tests.Fakes;

/// <summary>A small, known data set in an isolated in-memory database.</summary>
public static class TestData
{
    public const int NorthRegionId = 1;
    public const int SouthRegionId = 2;
    public const int NorthSiteId = 10;
    public const int SouthSiteId = 20;
    public const int NorthBuildingId = 100;
    public const int SouthBuildingId = 200;

    public const int RequesterId = 1;
    public const int OtherRequesterId = 2;
    public const int AdministratorId = 3;

    /// <summary>"Now" for unit tests: 1 June 2026, 09:00 UTC (10:00 UK time).</summary>
    public static readonly DateTimeOffset Now = new(2026, 6, 1, 9, 0, 0, TimeSpan.Zero);

    public static ClinicSpaceDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ClinicSpaceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new ClinicSpaceDbContext(options);

        db.Regions.AddRange(
            new Region
            {
                Id = NorthRegionId,
                Name = "North",
                Sites = { new Site { Id = NorthSiteId, Name = "North Hospital", Buildings = { new Building { Id = NorthBuildingId, Name = "North Block" } } } }
            },
            new Region
            {
                Id = SouthRegionId,
                Name = "South",
                Sites = { new Site { Id = SouthSiteId, Name = "South Clinic", Buildings = { new Building { Id = SouthBuildingId, Name = "South Block" } } } }
            });

        db.Users.AddRange(
            new User { Id = RequesterId, Username = "requester1", DisplayName = "Alice Smith", Email = "alice@test.example", Role = UserRole.Requester, PasswordHash = "x" },
            new User { Id = OtherRequesterId, Username = "requester2", DisplayName = "Ben Jones", Email = "ben@test.example", Role = UserRole.Requester, PasswordHash = "x" },
            new User { Id = AdministratorId, Username = "admin", DisplayName = "Chris Taylor", Email = "chris@test.example", Role = UserRole.Administrator, PasswordHash = "x" });

        db.SaveChanges();
        db.ChangeTracker.Clear();
        return db;
    }

    /// <summary>A valid request for the north building, starting in nine days.</summary>
    public static CreateRequestCommand ValidCommand() => new(
        CostCode: "abc123",
        BudgetHolderName: "Dana Budget",
        BudgetHolderEmail: "dana@test.example",
        RegionId: NorthRegionId,
        SiteId: NorthSiteId,
        BuildingId: NorthBuildingId,
        StartDateTime: new DateTime(2026, 6, 10, 9, 0, 0),
        EndDateTime: new DateTime(2026, 6, 10, 12, 0, 0),
        SinkRequired: true,
        ClinicalCouchRequired: false,
        AdditionalRequirements: "  Wheelchair access  ",
        AcceptTerms: true);
}
