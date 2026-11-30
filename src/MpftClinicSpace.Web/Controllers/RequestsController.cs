using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Infrastructure;
using MpftClinicSpace.Web.Security;
using MpftClinicSpace.Web.Services;
using MpftClinicSpace.Web.ViewModels;

namespace MpftClinicSpace.Web.Controllers;

/// <summary>Pages for requesters: My requests, new request and request details.</summary>
[Authorize(Roles = Roles.Requester)]

//* This is a page controller only (NOT API controller), so it should not appear in API Documentation
[ApiExplorerSettings(IgnoreApi = true)]
public class RequestsController(
    IRequestService requests,
    ILocationService locations,
    IUserService users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var myRequests = await requests.ListForRequesterAsync(User.GetUserId(), cancellationToken);
        return View(myRequests);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        // Filtering by requester means another user's request looks exactly like a
        // missing one (404), so request IDs cannot be probed.
        var request = await requests.GetForRequesterAsync(id, User.GetUserId(), cancellationToken);
        return request is null ? NotFound() : View(request);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CreateRequestViewModel();
        await PopulateFormAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateRequestViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormAsync(model, cancellationToken);
            return View(model);
        }

        var command = new CreateRequestCommand(
            CostCode: model.CostCode!,
            BudgetHolderName: model.BudgetHolderName!,
            BudgetHolderEmail: model.BudgetHolderEmail!,
            RegionId: model.RegionId!.Value,
            SiteId: model.SiteId!.Value,
            BuildingId: model.BuildingId!.Value,
            StartDateTime: model.StartDateTime!.Value,
            EndDateTime: model.EndDateTime!.Value,
            SinkRequired: model.SinkRequired!.Value,
            ClinicalCouchRequired: model.ClinicalCouchRequired!.Value,
            AdditionalRequirements: model.AdditionalRequirements,
            AcceptTerms: model.AcceptTerms);

        var result = await requests.CreateAsync(User.GetUserId(), command, cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var (field, message) in result.Errors)
            {
                ModelState.AddModelError(field, message);
            }

            await PopulateFormAsync(model, cancellationToken);
            return View(model);
        }

        TempData[FlashMessages.Success] =
            $"Request {RequestReference.Format(result.Value)} submitted. You will get an email when it has been reviewed.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Loads the read-only requester details and the location lists. When the form is
    /// redisplayed after an error, the site and building lists are rebuilt so the
    /// user's selections are kept.
    /// </summary>
    private async Task PopulateFormAsync(CreateRequestViewModel model, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(User.GetUserId(), cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user no longer exists.");

        model.RequesterName = user.DisplayName;
        model.RequesterEmail = user.Email;
        model.Regions = ToSelectList(await locations.GetRegionsAsync(cancellationToken));

        model.Sites = model.RegionId is { } regionId
            ? ToSelectList(await locations.GetSitesAsync(regionId, cancellationToken))
            : [];

        model.Buildings = model.SiteId is { } siteId
            ? ToSelectList(await locations.GetBuildingsAsync(siteId, cancellationToken))
            : [];
    }

    private static IReadOnlyList<SelectListItem> ToSelectList(IEnumerable<LocationOption> options) =>
        options.Select(o => new SelectListItem(o.Name, o.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToList();
}
