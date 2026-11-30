using Microsoft.AspNetCore.Mvc;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Web.Controllers.Api;

/// <summary>
/// Location lookups used by the Region → Site → Building selections on the request form.
/// Any signed-in user can call these (fallback authorisation policy).
/// </summary>
[ApiController]
[Route("api/locations")]
[Produces("application/json")]
public class LocationsApiController(ILocationService locations) : ControllerBase
{
    [HttpGet("regions")]
    public async Task<ActionResult<IReadOnlyList<LocationOption>>> GetRegions(CancellationToken cancellationToken) =>
        Ok(await locations.GetRegionsAsync(cancellationToken));

    [HttpGet("regions/{regionId:int}/sites")]
    public async Task<ActionResult<IReadOnlyList<LocationOption>>> GetSites(int regionId, CancellationToken cancellationToken) =>
        Ok(await locations.GetSitesAsync(regionId, cancellationToken));

    [HttpGet("sites/{siteId:int}/buildings")]
    public async Task<ActionResult<IReadOnlyList<LocationOption>>> GetBuildings(int siteId, CancellationToken cancellationToken) =>
        Ok(await locations.GetBuildingsAsync(siteId, cancellationToken));
}
