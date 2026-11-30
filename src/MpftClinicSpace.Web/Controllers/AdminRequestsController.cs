using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Infrastructure;
using MpftClinicSpace.Web.Security;
using MpftClinicSpace.Web.Services;
using MpftClinicSpace.Web.ViewModels;

namespace MpftClinicSpace.Web.Controllers;

/// <summary>Pages for administrators: all requests, request details and accept/reject.</summary>
[Authorize(Roles = Roles.Administrator)]
[Route("admin/requests")]
[ApiExplorerSettings(IgnoreApi = true)]
public class AdminRequestsController(IRequestService requests) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] RequestStatus? status,
        [FromQuery] string? search,
        [FromQuery] RequestSort sort = RequestSort.Newest,
        CancellationToken cancellationToken = default)
    {
        var results = await requests.ListAllAsync(new RequestListQuery(status, search, sort), cancellationToken);

        var model = new AdminRequestListViewModel
        {
            Requests = results,
            Status = status,
            Search = search,
            Sort = sort,
            AwaitingDecisionCount = await requests.CountAwaitingDecisionAsync(cancellationToken),
            StatusOptions = BuildStatusOptions(status),
            SortOptions = BuildSortOptions(sort)
        };

        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var request = await requests.GetAsync(id, cancellationToken);
        if (request is null)
        {
            return NotFound();
        }

        return View(new AdminRequestDetailsViewModel
        {
            Request = request,
            DecisionForm = new DecisionInputModel { ConcurrencyStamp = request.ConcurrencyStamp }
        });
    }

    [HttpPost("{id:int}/decision")]
    public async Task<IActionResult> Decide(
        int id,
        [Bind(Prefix = nameof(AdminRequestDetailsViewModel.DecisionForm))] DecisionInputModel input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await RedisplayDetailsAsync(id, input, cancellationToken);
        }

        var result = await requests.DecideAsync(
            id, User.GetUserId(), input.Decision!.Value, input.Reason, input.ConcurrencyStamp, cancellationToken);

        var reference = RequestReference.Format(id);
        switch (result.Outcome)
        {
            case DecisionOutcome.NotFound:
                return NotFound();

            case DecisionOutcome.NotAuthorised:
                return Forbid();

            case DecisionOutcome.ReasonRequired:
                ModelState.AddModelError(
                    $"{nameof(AdminRequestDetailsViewModel.DecisionForm)}.{nameof(DecisionInputModel.Reason)}",
                    "Enter a reason for rejecting this request");
                return await RedisplayDetailsAsync(id, input, cancellationToken);

            case DecisionOutcome.AlreadyDecided:
                TempData[FlashMessages.Error] = $"Request {reference} has already been decided. No changes were made.";
                break;

            case DecisionOutcome.ConcurrencyConflict:
                TempData[FlashMessages.Error] =
                    $"Request {reference} was changed by someone else while you were viewing it. Check the latest details and try again.";
                break;

            case DecisionOutcome.Success:
                var verb = input.Decision == RequestDecision.Accept ? "accepted" : "rejected";
                if (result.NotificationSent)
                {
                    TempData[FlashMessages.Success] = $"Request {reference} {verb}. The requester has been sent an email.";
                }
                else
                {
                    TempData[FlashMessages.Warning] =
                        $"Request {reference} {verb}, but the email to the requester could not be sent. Please contact them directly.";
                }

                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> RedisplayDetailsAsync(int id, DecisionInputModel input, CancellationToken cancellationToken)
    {
        var request = await requests.GetAsync(id, cancellationToken);
        if (request is null)
        {
            return NotFound();
        }

        return View(nameof(Details), new AdminRequestDetailsViewModel { Request = request, DecisionForm = input });
    }

    private static List<SelectListItem> BuildStatusOptions(RequestStatus? selected)
    {
        var options = new List<SelectListItem> { new("All statuses", string.Empty, selected is null) };
        options.AddRange(Enum.GetValues<RequestStatus>()
            .Select(s => new SelectListItem(s.ToString(), s.ToString(), s == selected)));
        return options;
    }

    private static List<SelectListItem> BuildSortOptions(RequestSort selected) =>
    [
        new("Newest first", nameof(RequestSort.Newest), selected == RequestSort.Newest),
        new("Oldest first", nameof(RequestSort.Oldest), selected == RequestSort.Oldest),
        new("Start date (soonest first)", nameof(RequestSort.StartSoonest), selected == RequestSort.StartSoonest)
    ];
}
