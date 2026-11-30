using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MpftClinicSpace.Tests.Fakes;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Tests.Unit;

public sealed class RequestServiceTests : IDisposable
{
    private readonly ClinicSpaceDbContext _db = TestData.CreateDbContext();
    private readonly FakeNotificationService _notifications = new();
    private readonly RequestService _service;

    public RequestServiceTests()
    {
        _service = new RequestService(
            _db,
            new FixedTimeProvider(TestData.Now),
            _notifications,
            NullLogger<RequestService>.Instance);
    }

    public void Dispose() => _db.Dispose();

    // ---------- Creating requests ----------

    [Fact]
    public async Task CreateAsync_ValidRequest_IsStoredAsSubmitted()
    {
        var result = await _service.CreateAsync(TestData.RequesterId, TestData.ValidCommand());

        Assert.True(result.Succeeded);
        var stored = await _db.ClinicalSpaceRequests.SingleAsync(r => r.Id == result.Value);
        Assert.Equal(RequestStatus.Submitted, stored.Status);
        Assert.Equal(TestData.RequesterId, stored.RequesterId);
        Assert.Equal(TestData.NorthBuildingId, stored.BuildingId);
        Assert.Equal("ABC123", stored.CostCode);
        Assert.Equal("Wheelchair access", stored.AdditionalRequirements);
        Assert.Equal(TestData.Now.UtcDateTime, stored.CreatedAtUtc);
        Assert.Equal(TestData.Now.UtcDateTime, stored.TermsAcceptedAtUtc);
    }

    [Fact]
    public async Task CreateAsync_EndBeforeStart_ReturnsEndDateError()
    {
        var command = TestData.ValidCommand() with { EndDateTime = new DateTime(2026, 6, 10, 8, 0, 0) };

        var result = await _service.CreateAsync(TestData.RequesterId, command);

        Assert.False(result.Succeeded);
        Assert.True(result.Errors.ContainsKey(nameof(CreateRequestCommand.EndDateTime)));
        Assert.Empty(_db.ClinicalSpaceRequests);
    }

    [Fact]
    public async Task CreateAsync_StartInThePast_ReturnsStartDateError()
    {
        // "Now" is 10:00 UK time on 1 June 2026, so 09:30 that day has passed.
        var command = TestData.ValidCommand() with
        {
            StartDateTime = new DateTime(2026, 6, 1, 9, 30, 0),
            EndDateTime = new DateTime(2026, 6, 1, 11, 0, 0)
        };

        var result = await _service.CreateAsync(TestData.RequesterId, command);

        Assert.False(result.Succeeded);
        Assert.True(result.Errors.ContainsKey(nameof(CreateRequestCommand.StartDateTime)));
    }

    [Fact]
    public async Task CreateAsync_BuildingFromAnotherSite_IsRejected()
    {
        // A tampered form: north region and site, but the south building.
        var command = TestData.ValidCommand() with { BuildingId = TestData.SouthBuildingId };

        var result = await _service.CreateAsync(TestData.RequesterId, command);

        Assert.False(result.Succeeded);
        Assert.True(result.Errors.ContainsKey(nameof(CreateRequestCommand.BuildingId)));
    }

    [Fact]
    public async Task CreateAsync_TermsNotAccepted_IsRejected()
    {
        var command = TestData.ValidCommand() with { AcceptTerms = false };

        var result = await _service.CreateAsync(TestData.RequesterId, command);

        Assert.False(result.Succeeded);
        Assert.True(result.Errors.ContainsKey(nameof(CreateRequestCommand.AcceptTerms)));
    }

    [Fact]
    public async Task CreateAsync_ByAdministrator_IsRejected()
    {
        var result = await _service.CreateAsync(TestData.AdministratorId, TestData.ValidCommand());

        Assert.False(result.Succeeded);
    }

    // ---------- Viewing requests ----------

    [Fact]
    public async Task GetForRequesterAsync_AnotherUsersRequest_ReturnsNull()
    {
        var requestId = await CreateValidRequestAsync();

        var asOwner = await _service.GetForRequesterAsync(requestId, TestData.RequesterId);
        var asSomeoneElse = await _service.GetForRequesterAsync(requestId, TestData.OtherRequesterId);

        Assert.NotNull(asOwner);
        Assert.Null(asSomeoneElse);
    }

    [Fact]
    public async Task ListForRequesterAsync_ReturnsOnlyTheirOwnRequests()
    {
        await CreateValidRequestAsync(TestData.RequesterId);
        await CreateValidRequestAsync(TestData.OtherRequesterId);

        var mine = await _service.ListForRequesterAsync(TestData.RequesterId);

        var request = Assert.Single(mine);
        Assert.Equal("Alice Smith", request.RequesterName);
    }

    [Fact]
    public async Task ListAllAsync_FiltersByStatus()
    {
        var acceptedId = await CreateValidRequestAsync();
        await CreateValidRequestAsync();
        await AcceptAsync(acceptedId);

        var submitted = await _service.ListAllAsync(new RequestListQuery(Status: RequestStatus.Submitted));
        var accepted = await _service.ListAllAsync(new RequestListQuery(Status: RequestStatus.Accepted));

        Assert.Single(submitted);
        Assert.Equal(acceptedId, Assert.Single(accepted).Id);
    }

    [Fact]
    public async Task ListAllAsync_SearchByReference_FindsTheRequest()
    {
        var id = await CreateValidRequestAsync();
        await CreateValidRequestAsync();

        var results = await _service.ListAllAsync(new RequestListQuery(Search: RequestReference.Format(id)));

        Assert.Equal(id, Assert.Single(results).Id);
    }

    // ---------- Decisions ----------

    [Fact]
    public async Task DecideAsync_Accept_UpdatesStatusAndNotifiesRequester()
    {
        var id = await CreateValidRequestAsync();
        var stamp = await GetStampAsync(id);

        var result = await _service.DecideAsync(id, TestData.AdministratorId, RequestDecision.Accept, null, stamp);

        Assert.Equal(DecisionOutcome.Success, result.Outcome);
        Assert.True(result.NotificationSent);

        var stored = await _db.ClinicalSpaceRequests.AsNoTracking().SingleAsync(r => r.Id == id);
        Assert.Equal(RequestStatus.Accepted, stored.Status);
        Assert.Equal(TestData.AdministratorId, stored.DecidedById);
        Assert.NotEqual(stamp, stored.ConcurrencyStamp);

        var notified = Assert.Single(_notifications.Sent);
        Assert.Equal(RequestStatus.Accepted, notified.Status);
        Assert.Equal("alice@test.example", notified.RequesterEmail);
    }

    [Fact]
    public async Task DecideAsync_RejectWithoutReason_IsRefused()
    {
        var id = await CreateValidRequestAsync();

        var result = await _service.DecideAsync(id, TestData.AdministratorId, RequestDecision.Reject, "   ", await GetStampAsync(id));

        Assert.Equal(DecisionOutcome.ReasonRequired, result.Outcome);
        Assert.Equal(RequestStatus.Submitted, (await _service.GetAsync(id))!.Status);
        Assert.Empty(_notifications.Sent);
    }

    [Fact]
    public async Task DecideAsync_RejectWithReason_StoresTheReason()
    {
        var id = await CreateValidRequestAsync();

        var result = await _service.DecideAsync(
            id, TestData.AdministratorId, RequestDecision.Reject, " Room unavailable that day ", await GetStampAsync(id));

        Assert.Equal(DecisionOutcome.Success, result.Outcome);
        var details = await _service.GetAsync(id);
        Assert.Equal(RequestStatus.Rejected, details!.Status);
        Assert.Equal("Room unavailable that day", details.DecisionReason);
    }

    [Fact]
    public async Task DecideAsync_AlreadyDecided_IsRefused()
    {
        var id = await CreateValidRequestAsync();
        await AcceptAsync(id);

        var result = await _service.DecideAsync(
            id, TestData.AdministratorId, RequestDecision.Reject, "Changed my mind", await GetStampAsync(id));

        Assert.Equal(DecisionOutcome.AlreadyDecided, result.Outcome);
        Assert.Equal(RequestStatus.Accepted, (await _service.GetAsync(id))!.Status);
    }

    [Fact]
    public async Task DecideAsync_StaleConcurrencyStamp_IsRefused()
    {
        var id = await CreateValidRequestAsync();

        var result = await _service.DecideAsync(id, TestData.AdministratorId, RequestDecision.Accept, null, Guid.NewGuid());

        Assert.Equal(DecisionOutcome.ConcurrencyConflict, result.Outcome);
        Assert.Equal(RequestStatus.Submitted, (await _service.GetAsync(id))!.Status);
    }

    [Fact]
    public async Task DecideAsync_ByRequester_IsRefused()
    {
        var id = await CreateValidRequestAsync();

        var result = await _service.DecideAsync(id, TestData.RequesterId, RequestDecision.Accept, null, await GetStampAsync(id));

        Assert.Equal(DecisionOutcome.NotAuthorised, result.Outcome);
    }

    [Fact]
    public async Task DecideAsync_UnknownRequest_ReturnsNotFound()
    {
        var result = await _service.DecideAsync(9999, TestData.AdministratorId, RequestDecision.Accept, null, Guid.NewGuid());

        Assert.Equal(DecisionOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task DecideAsync_EmailFails_DecisionIsStillSaved()
    {
        var id = await CreateValidRequestAsync();
        _notifications.ShouldFail = true;

        var result = await _service.DecideAsync(id, TestData.AdministratorId, RequestDecision.Accept, null, await GetStampAsync(id));

        Assert.Equal(DecisionOutcome.Success, result.Outcome);
        Assert.False(result.NotificationSent);
        Assert.Equal(RequestStatus.Accepted, (await _service.GetAsync(id))!.Status);
    }

    // ---------- Helpers ----------

    private async Task<int> CreateValidRequestAsync(int requesterId = TestData.RequesterId)
    {
        var result = await _service.CreateAsync(requesterId, TestData.ValidCommand());
        Assert.True(result.Succeeded);
        _db.ChangeTracker.Clear();
        return result.Value;
    }

    private async Task<Guid> GetStampAsync(int id) => (await _service.GetAsync(id))!.ConcurrencyStamp;

    private async Task AcceptAsync(int id)
    {
        var result = await _service.DecideAsync(id, TestData.AdministratorId, RequestDecision.Accept, null, await GetStampAsync(id));
        Assert.Equal(DecisionOutcome.Success, result.Outcome);
        _db.ChangeTracker.Clear();
    }
}
