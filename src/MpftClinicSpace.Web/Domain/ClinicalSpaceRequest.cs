namespace MpftClinicSpace.Web.Domain;

/// <summary>
/// A request for a clinical space. State changes go through methods on this class
/// (<see cref="Submit"/>, <see cref="Accept"/>, <see cref="Reject"/>) so that the
/// workflow rules live in one place and cannot be bypassed by setting properties.
/// </summary>
public class ClinicalSpaceRequest
{
    // Required by Entity Framework Core.
    private ClinicalSpaceRequest()
    {
    }

    public int Id { get; private set; }

    public int RequesterId { get; private set; }

    public User Requester { get; private set; } = null!;

    public string CostCode { get; private set; } = string.Empty;

    public string BudgetHolderName { get; private set; } = string.Empty;

    public string BudgetHolderEmail { get; private set; } = string.Empty;

    /// <summary>
    /// Only the building is stored. Site and region are reached through the building,
    /// so the location can never be inconsistent.
    /// </summary>
    public int BuildingId { get; private set; }

    public Building Building { get; private set; } = null!;

    /// <summary>Requested start, as UK local wall-clock time entered by the requester.</summary>
    public DateTime StartDateTime { get; private set; }

    /// <summary>Requested end, as UK local wall-clock time entered by the requester.</summary>
    public DateTime EndDateTime { get; private set; }

    public bool SinkRequired { get; private set; }

    public bool ClinicalCouchRequired { get; private set; }

    public string? AdditionalRequirements { get; private set; }

    public DateTime TermsAcceptedAtUtc { get; private set; }

    public RequestStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public int? DecidedById { get; private set; }

    public User? DecidedBy { get; private set; }

    public DateTime? DecidedAtUtc { get; private set; }

    public string? DecisionReason { get; private set; }

    //*
    //In this app it's "first save wins", not "last save wins".
    //The second admin isn't shown a raw exception, though:
    //the exception is caught and turned into a friendly message.
    /// <summary>
    /// Optimistic concurrency token. Changes on every state change so that two
    /// administrators cannot silently overwrite each other's decision.
    /// </summary>
    public Guid ConcurrencyStamp { get; private set; }

    //*Common domain-driven design pattern
    //Requests have a workflow, so I put the rules on the entity itself.
    //Its state can only change through methods like Submit, Accept and Reject, which enforce the rules,
    //so invalid states can't be created from anywhere in the code.
    //The service handles everything that needs the database, then calls those methods.
    //It's a common domain-driven design pattern, used here only where there's real behaviour to protect.
    public static ClinicalSpaceRequest Submit(
        int requesterId,
        string costCode,
        string budgetHolderName,
        string budgetHolderEmail,
        int buildingId,
        DateTime startDateTime,
        DateTime endDateTime,
        bool sinkRequired,
        bool clinicalCouchRequired,
        string? additionalRequirements,
        DateTime nowUtc)
    {
        if (endDateTime <= startDateTime)
        {
            throw new ArgumentException("The end date and time must be after the start date and time.", nameof(endDateTime));
        }

        return new ClinicalSpaceRequest
        {
            RequesterId = requesterId,
            CostCode = costCode.Trim().ToUpperInvariant(),
            BudgetHolderName = budgetHolderName.Trim(),
            BudgetHolderEmail = budgetHolderEmail.Trim(),
            BuildingId = buildingId,
            StartDateTime = startDateTime,
            EndDateTime = endDateTime,
            SinkRequired = sinkRequired,
            ClinicalCouchRequired = clinicalCouchRequired,
            AdditionalRequirements = string.IsNullOrWhiteSpace(additionalRequirements) ? null : additionalRequirements.Trim(),
            TermsAcceptedAtUtc = nowUtc,
            Status = RequestStatus.Submitted,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            ConcurrencyStamp = Guid.NewGuid()
        };
    }

    public void Accept(int administratorId, DateTime nowUtc, string? notes) =>
        Decide(RequestStatus.Accepted, administratorId, nowUtc, notes);

    public void Reject(int administratorId, DateTime nowUtc, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("A reason is required when rejecting a request.", nameof(reason));
        }

        Decide(RequestStatus.Rejected, administratorId, nowUtc, reason);
    }

    private void Decide(RequestStatus newStatus, int administratorId, DateTime nowUtc, string? reason)
    {
        if (Status != RequestStatus.Submitted)
        {
            throw new InvalidOperationException($"Request {Id} has already been {Status.ToString().ToLowerInvariant()}.");
        }

        Status = newStatus;
        DecidedById = administratorId;
        DecidedAtUtc = nowUtc;
        DecisionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }
}
