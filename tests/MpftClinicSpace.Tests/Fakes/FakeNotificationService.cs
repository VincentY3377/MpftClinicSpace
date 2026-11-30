using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Tests.Fakes;

public sealed class FakeNotificationService : IRequestNotificationService
{
    public List<RequestDetails> Sent { get; } = [];

    /// <summary>Set to true to simulate the mail server being unavailable.</summary>
    public bool ShouldFail { get; set; }

    public Task SendDecisionNotificationAsync(RequestDetails request, CancellationToken cancellationToken = default)
    {
        if (ShouldFail)
        {
            throw new InvalidOperationException("Simulated email failure.");
        }

        Sent.Add(request);
        return Task.CompletedTask;
    }
}
