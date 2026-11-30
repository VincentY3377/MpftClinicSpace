using Microsoft.Extensions.Options;
using MpftClinicSpace.Tests.Fakes;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Tests.Unit;

public class RequestNotificationServiceTests
{
    private readonly FakeEmailSender _sender = new();
    private readonly RequestNotificationService _service;

    public RequestNotificationServiceTests()
    {
        _service = new RequestNotificationService(_sender, Options.Create(new AppOptions { BaseUrl = "https://clinicspace.test/" }));
    }

    private static RequestDetails Decided(RequestStatus status, string? reason = null) => new()
    {
        Id = 42,
        RequesterName = "Alice Smith",
        RequesterEmail = "alice@test.example",
        RegionName = "North",
        SiteName = "North Hospital",
        BuildingName = "North Block",
        CostCode = "ABC123",
        StartDateTime = new DateTime(2026, 6, 10, 9, 0, 0),
        EndDateTime = new DateTime(2026, 6, 10, 12, 0, 0),
        Status = status,
        DecisionReason = reason
    };

    [Fact]
    public async Task Accepted_EmailsTheRequesterWithALink()
    {
        await _service.SendDecisionNotificationAsync(Decided(RequestStatus.Accepted));

        var message = Assert.Single(_sender.Messages);
        Assert.Equal("alice@test.example", message.ToAddress);
        Assert.Equal("Your clinical space request CSR-000042 has been accepted", message.Subject);
        Assert.Contains("https://clinicspace.test/Requests/Details/42", message.TextBody);
        Assert.Contains("North Block, North Hospital, North", message.TextBody);
    }

    [Fact]
    public async Task Rejected_IncludesTheReason()
    {
        await _service.SendDecisionNotificationAsync(Decided(RequestStatus.Rejected, "Room closed for maintenance"));

        var message = Assert.Single(_sender.Messages);
        Assert.Contains("has been rejected", message.Subject);
        Assert.Contains("Reason for rejection:", message.TextBody);
        Assert.Contains("Room closed for maintenance", message.TextBody);
    }

    [Fact]
    public async Task Submitted_Throws_BecauseThereIsNothingToNotify()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SendDecisionNotificationAsync(Decided(RequestStatus.Submitted)));
        Assert.Empty(_sender.Messages);
    }
}
