namespace MpftClinicSpace.Web.Services;

public interface IRequestNotificationService
{
    /// <summary>Emails the requester to tell them their request was accepted or rejected.</summary>
    Task SendDecisionNotificationAsync(RequestDetails request, CancellationToken cancellationToken = default);
}
