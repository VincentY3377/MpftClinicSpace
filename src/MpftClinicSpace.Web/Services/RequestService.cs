using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Infrastructure;

namespace MpftClinicSpace.Web.Services;

public sealed class RequestService(
    ClinicSpaceDbContext db,
    TimeProvider time,
    IRequestNotificationService notifications,
    ILogger<RequestService> logger) : IRequestService
{
    public async Task<ServiceResult<int>> CreateAsync(int requesterId, CreateRequestCommand command, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string>();

        var requesterCanSubmit = await db.Users.AnyAsync(
            u => u.Id == requesterId && u.IsActive && u.Role == UserRole.Requester,
            cancellationToken);
        if (!requesterCanSubmit)
        {
            errors[string.Empty] = "Your account is not able to submit requests.";
            return ServiceResult<int>.Failure(errors);
        }

        if (command.StartDateTime <= UkTime.Now(time))
        {
            errors[nameof(command.StartDateTime)] = "The start date and time must be in the future";
        }

        if (command.EndDateTime <= command.StartDateTime)
        {
            errors[nameof(command.EndDateTime)] = "The end date and time must be after the start date and time";
        }

        // The posted IDs are not trusted: check the building exists and really is in the chosen site and region.
        var building = await db.Buildings.AsNoTracking()
            .Include(b => b.Site)
            .SingleOrDefaultAsync(b => b.Id == command.BuildingId, cancellationToken);
        if (building is null)
        {
            errors[nameof(command.BuildingId)] = "Select a building";
        }
        else if (building.SiteId != command.SiteId || building.Site.RegionId != command.RegionId)
        {
            errors[nameof(command.BuildingId)] = "The selected building is not in the selected site and region";
        }

        if (!command.AcceptTerms)
        {
            errors[nameof(command.AcceptTerms)] = "You must accept the terms and conditions";
        }

        if (errors.Count > 0)
        {
            return ServiceResult<int>.Failure(errors);
        }

        var request = ClinicalSpaceRequest.Submit(
            requesterId: requesterId,
            costCode: command.CostCode,
            budgetHolderName: command.BudgetHolderName,
            budgetHolderEmail: command.BudgetHolderEmail,
            buildingId: command.BuildingId,
            startDateTime: command.StartDateTime,
            endDateTime: command.EndDateTime,
            sinkRequired: command.SinkRequired,
            clinicalCouchRequired: command.ClinicalCouchRequired,
            additionalRequirements: command.AdditionalRequirements,
            nowUtc: time.GetUtcNow().UtcDateTime);

        db.ClinicalSpaceRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Request {RequestId} submitted by user {UserId}.", request.Id, requesterId);
        return ServiceResult<int>.Success(request.Id);
    }

    public async Task<IReadOnlyList<RequestSummary>> ListForRequesterAsync(int requesterId, CancellationToken cancellationToken = default) =>
        await ProjectSummaries(
                db.ClinicalSpaceRequests
                    .Where(r => r.RequesterId == requesterId)
                    .OrderByDescending(r => r.CreatedAtUtc)
                    .ThenByDescending(r => r.Id))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RequestSummary>> ListAllAsync(RequestListQuery query, CancellationToken cancellationToken = default)
    {
        //My notes:
        //IQueryable is a description of a query that EF keeps building up.
        //Nothing goes to the database until ToListAsync() at the end.

        IQueryable<ClinicalSpaceRequest> requests = db.ClinicalSpaceRequests;

        if (query.Status is { } status)
        {
            requests = requests.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var isReference = RequestReference.TryParse(term, out var id);
            requests = requests.Where(r =>
                (isReference && r.Id == id) ||
                r.CostCode.Contains(term) ||
                r.Requester.DisplayName.Contains(term) ||
                r.Building.Name.Contains(term) ||
                r.Building.Site.Name.Contains(term));
        }

        requests = query.Sort switch
        {
            RequestSort.Oldest => requests.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id),
            RequestSort.StartSoonest => requests.OrderBy(r => r.StartDateTime).ThenBy(r => r.Id),
            _ => requests.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
        };

        //var requestSQL = ProjectSummaries(requests).ToQueryString();

        return await ProjectSummaries(requests).ToListAsync(cancellationToken);
    }

    public Task<int> CountAwaitingDecisionAsync(CancellationToken cancellationToken = default) =>
        db.ClinicalSpaceRequests.CountAsync(r => r.Status == RequestStatus.Submitted, cancellationToken);

    public Task<RequestDetails?> GetForRequesterAsync(int requestId, int requesterId, CancellationToken cancellationToken = default) =>
        ProjectDetails(db.ClinicalSpaceRequests.Where(r => r.Id == requestId && r.RequesterId == requesterId))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<RequestDetails?> GetAsync(int requestId, CancellationToken cancellationToken = default) =>
        ProjectDetails(db.ClinicalSpaceRequests.Where(r => r.Id == requestId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<DecisionResult> DecideAsync(
        int requestId,
        int administratorId,
        RequestDecision decision,
        string? reason,
        Guid expectedConcurrencyStamp,
        CancellationToken cancellationToken = default)
    {
        // Defence in depth: the controller already restricts this to administrators.
        var isAdministrator = await db.Users.AnyAsync(
            u => u.Id == administratorId && u.IsActive && u.Role == UserRole.Administrator,
            cancellationToken);
        if (!isAdministrator)
        {
            return new DecisionResult(DecisionOutcome.NotAuthorised);
        }

        var request = await db.ClinicalSpaceRequests.SingleOrDefaultAsync(r => r.Id == requestId, cancellationToken);
        if (request is null)
        {
            return new DecisionResult(DecisionOutcome.NotFound);
        }

        if (request.Status != RequestStatus.Submitted)
        {
            return new DecisionResult(DecisionOutcome.AlreadyDecided);
        }

        // The administrator was looking at an older version of the request.
        if (request.ConcurrencyStamp != expectedConcurrencyStamp)
        {
            return new DecisionResult(DecisionOutcome.ConcurrencyConflict);
        }

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (decision == RequestDecision.Reject && trimmedReason is null)
        {
            return new DecisionResult(DecisionOutcome.ReasonRequired);
        }

        var nowUtc = time.GetUtcNow().UtcDateTime;
        if (decision == RequestDecision.Accept)
        {
            request.Accept(administratorId, nowUtc, trimmedReason);
        }
        else
        {
            request.Reject(administratorId, nowUtc, trimmedReason!);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another administrator saved a decision between our read and our write.
            logger.LogWarning("Concurrency conflict deciding request {RequestId}.", requestId);
            return new DecisionResult(DecisionOutcome.ConcurrencyConflict);
        }

        logger.LogInformation(
            "Request {RequestId} {Status} by administrator {AdministratorId}.",
            requestId, request.Status, administratorId);

        var details = await ProjectDetails(db.ClinicalSpaceRequests.Where(r => r.Id == requestId)).SingleAsync(cancellationToken);
        var notificationSent = await TryNotifyRequesterAsync(details, cancellationToken);

        return new DecisionResult(DecisionOutcome.Success, notificationSent);
    }

    /// <summary>
    /// The decision is already saved, so an email failure must not undo it. The failure is
    /// logged and reported back so the administrator can follow up. A production system
    /// would use an outbox table and a background sender to retry automatically.
    /// </summary>
    private async Task<bool> TryNotifyRequesterAsync(RequestDetails details, CancellationToken cancellationToken)
    {
        try
        {
            await notifications.SendDecisionNotificationAsync(details, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to send the decision email for request {RequestId}.", details.Id);
            return false;
        }
    }

    private static IQueryable<RequestSummary> ProjectSummaries(IQueryable<ClinicalSpaceRequest> query) =>
        query.AsNoTracking().Select(r => new RequestSummary
        {
            Id = r.Id,
            RequesterName = r.Requester.DisplayName,
            RegionName = r.Building.Site.Region.Name,
            SiteName = r.Building.Site.Name,
            BuildingName = r.Building.Name,
            StartDateTime = r.StartDateTime,
            EndDateTime = r.EndDateTime,
            Status = r.Status,
            CreatedAtUtc = r.CreatedAtUtc
        });

    private static IQueryable<RequestDetails> ProjectDetails(IQueryable<ClinicalSpaceRequest> query) =>
        query.AsNoTracking().Select(r => new RequestDetails
        {
            Id = r.Id,
            RequesterId = r.RequesterId,
            RequesterName = r.Requester.DisplayName,
            RequesterEmail = r.Requester.Email,
            CostCode = r.CostCode,
            BudgetHolderName = r.BudgetHolderName,
            BudgetHolderEmail = r.BudgetHolderEmail,
            RegionName = r.Building.Site.Region.Name,
            SiteName = r.Building.Site.Name,
            BuildingName = r.Building.Name,
            StartDateTime = r.StartDateTime,
            EndDateTime = r.EndDateTime,
            SinkRequired = r.SinkRequired,
            ClinicalCouchRequired = r.ClinicalCouchRequired,
            AdditionalRequirements = r.AdditionalRequirements,
            TermsAcceptedAtUtc = r.TermsAcceptedAtUtc,
            Status = r.Status,
            CreatedAtUtc = r.CreatedAtUtc,
            UpdatedAtUtc = r.UpdatedAtUtc,
            DecidedByName = r.DecidedBy != null ? r.DecidedBy.DisplayName : null,
            DecidedAtUtc = r.DecidedAtUtc,
            DecisionReason = r.DecisionReason,
            ConcurrencyStamp = r.ConcurrencyStamp
        });
}
