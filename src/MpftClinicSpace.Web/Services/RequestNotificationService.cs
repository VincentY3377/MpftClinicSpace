using System.Text;
using Microsoft.Extensions.Options;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Infrastructure;
using MpftClinicSpace.Web.Services.Email;

namespace MpftClinicSpace.Web.Services;

/// <summary>Builds the content of notification emails. How they are delivered is up to <see cref="IEmailSender"/>.</summary>
public sealed class RequestNotificationService(
    IEmailSender emailSender,
    IOptions<AppOptions> appOptions) : IRequestNotificationService
{
    public Task SendDecisionNotificationAsync(RequestDetails request, CancellationToken cancellationToken = default)
    {
        var outcome = request.Status switch
        {
            RequestStatus.Accepted => "accepted",
            RequestStatus.Rejected => "rejected",
            _ => throw new InvalidOperationException($"Request {request.Id} has not been decided, so there is nothing to notify.")
        };

        var link = $"{appOptions.Value.BaseUrl.TrimEnd('/')}/Requests/Details/{request.Id}";

        var body = new StringBuilder()
            .AppendLine($"Dear {request.RequesterName},")
            .AppendLine()
            .AppendLine($"Your clinical space request {request.Reference} has been {outcome}.")
            .AppendLine()
            .AppendLine($"Location:   {request.BuildingName}, {request.SiteName}, {request.RegionName}")
            .AppendLine($"Start:      {DateDisplay.Format(request.StartDateTime)}")
            .AppendLine($"End:        {DateDisplay.Format(request.EndDateTime)}")
            .AppendLine($"Cost code:  {request.CostCode}");

        if (!string.IsNullOrWhiteSpace(request.DecisionReason))
        {
            body.AppendLine()
                .AppendLine(request.Status == RequestStatus.Rejected ? "Reason for rejection:" : "Notes from the administrator:")
                .AppendLine(request.DecisionReason);
        }

        body.AppendLine()
            .AppendLine($"View your request: {link}")
            .AppendLine()
            .AppendLine("This is an automated message from MPFT Clinic Space. Please do not reply to this email.");

        var message = new EmailMessage(
            ToAddress: request.RequesterEmail,
            ToName: request.RequesterName,
            Subject: $"Your clinical space request {request.Reference} has been {outcome}",
            TextBody: body.ToString());

        return emailSender.SendAsync(message, cancellationToken);
    }
}
