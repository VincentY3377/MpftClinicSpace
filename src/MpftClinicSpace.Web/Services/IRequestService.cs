using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.Services;

public interface IRequestService
{
    /// <summary>Validates and stores a new request with a status of Submitted.</summary>
    Task<ServiceResult<int>> CreateAsync(int requesterId, CreateRequestCommand command, CancellationToken cancellationToken = default);

    /// <summary>The requester's own requests, newest first.</summary>
    Task<IReadOnlyList<RequestSummary>> ListForRequesterAsync(int requesterId, CancellationToken cancellationToken = default);

    /// <summary>All requests, for administrators.</summary>
    Task<IReadOnlyList<RequestSummary>> ListAllAsync(RequestListQuery query, CancellationToken cancellationToken = default);

    Task<int> CountAwaitingDecisionAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the request only if it belongs to the given requester; otherwise null.</summary>
    Task<RequestDetails?> GetForRequesterAsync(int requestId, int requesterId, CancellationToken cancellationToken = default);

    /// <summary>Returns any request. For administrators only.</summary>
    Task<RequestDetails?> GetAsync(int requestId, CancellationToken cancellationToken = default);

    /// <summary>Accepts or rejects a submitted request and notifies the requester by email.</summary>
    Task<DecisionResult> DecideAsync(
        int requestId,
        int administratorId,
        RequestDecision decision,
        string? reason,
        Guid expectedConcurrencyStamp,
        CancellationToken cancellationToken = default);
}
