using Microsoft.AspNetCore.Mvc;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Security;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Web.Controllers.Api;

/// <summary>
/// Read-only JSON access to requests, using the same service and access rules as the pages.
/// Administrators see every request; requesters see only their own. This is the seam a
/// separate front end (for example React) would use.
/// </summary>
[ApiController]
[Route("api/requests")]
[Produces("application/json")]
public class RequestsApiController(IRequestService requests) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<RequestSummary>>> GetRequests(
        [FromQuery] RequestStatus? status,
        CancellationToken cancellationToken)
    {
        if (User.IsAdministrator())
        {
            return Ok(await requests.ListAllAsync(new RequestListQuery(Status: status), cancellationToken));
        }

        var mine = await requests.ListForRequesterAsync(User.GetUserId(), cancellationToken);
        return Ok(status is null ? mine : mine.Where(r => r.Status == status).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RequestDetails>> GetRequest(int id, CancellationToken cancellationToken)
    {
        var request = User.IsAdministrator()
            ? await requests.GetAsync(id, cancellationToken)
            : await requests.GetForRequesterAsync(id, User.GetUserId(), cancellationToken);

        return request is null ? NotFound() : Ok(request);
    }
}
