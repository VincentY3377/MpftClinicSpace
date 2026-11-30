using Microsoft.AspNetCore.Mvc.Rendering;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Web.ViewModels;

public sealed class AdminRequestListViewModel
{
    public IReadOnlyList<RequestSummary> Requests { get; init; } = [];

    public RequestStatus? Status { get; init; }

    public string? Search { get; init; }

    public RequestSort Sort { get; init; }

    public int AwaitingDecisionCount { get; init; }

    public IReadOnlyList<SelectListItem> StatusOptions { get; init; } = [];

    public IReadOnlyList<SelectListItem> SortOptions { get; init; } = [];

    public bool IsFiltered => Status.HasValue || !string.IsNullOrWhiteSpace(Search);
}
