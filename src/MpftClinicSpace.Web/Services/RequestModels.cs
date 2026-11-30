using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Services;

/// <summary>Input for creating a request. Property names match the form fields.</summary>
public sealed record CreateRequestCommand(
    string CostCode,
    string BudgetHolderName,
    string BudgetHolderEmail,
    int RegionId,
    int SiteId,
    int BuildingId,
    DateTime StartDateTime,
    DateTime EndDateTime,
    bool SinkRequired,
    bool ClinicalCouchRequired,
    string? AdditionalRequirements,
    bool AcceptTerms);

public enum RequestSort
{
    Newest = 0,
    Oldest = 1,
    StartSoonest = 2
}

public sealed record RequestListQuery(RequestStatus? Status = null, string? Search = null, RequestSort Sort = RequestSort.Newest);

/// <summary>A row in a request list.</summary>
public class RequestSummary
{
    public int Id { get; init; }

    public string Reference => RequestReference.Format(Id);

    public string RequesterName { get; init; } = string.Empty;

    public string RegionName { get; init; } = string.Empty;

    public string SiteName { get; init; } = string.Empty;

    public string BuildingName { get; init; } = string.Empty;

    public DateTime StartDateTime { get; init; }

    public DateTime EndDateTime { get; init; }

    public RequestStatus Status { get; init; }

    public DateTime CreatedAtUtc { get; init; }
}

/// <summary>Everything shown on a request's details page.</summary>
public sealed class RequestDetails : RequestSummary
{
    public int RequesterId { get; init; }

    public string RequesterEmail { get; init; } = string.Empty;

    public string CostCode { get; init; } = string.Empty;

    public string BudgetHolderName { get; init; } = string.Empty;

    public string BudgetHolderEmail { get; init; } = string.Empty;

    public bool SinkRequired { get; init; }

    public bool ClinicalCouchRequired { get; init; }

    public string? AdditionalRequirements { get; init; }

    public DateTime TermsAcceptedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public string? DecidedByName { get; init; }

    public DateTime? DecidedAtUtc { get; init; }

    public string? DecisionReason { get; init; }

    public Guid ConcurrencyStamp { get; init; }
}

public enum DecisionOutcome
{
    Success,
    NotFound,
    NotAuthorised,
    AlreadyDecided,
    ConcurrencyConflict,
    ReasonRequired
}

/// <param name="Outcome">What happened to the decision.</param>
/// <param name="NotificationSent">Whether the requester's email was sent. Only meaningful on success.</param>
public sealed record DecisionResult(DecisionOutcome Outcome, bool NotificationSent = false);

public sealed record LocationOption(int Id, string Name);
