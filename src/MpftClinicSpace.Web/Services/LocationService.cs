using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Data;

namespace MpftClinicSpace.Web.Services;

public sealed class LocationService(ClinicSpaceDbContext db) : ILocationService
{
    public async Task<IReadOnlyList<LocationOption>> GetRegionsAsync(CancellationToken cancellationToken = default) =>
        await db.Regions.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new LocationOption(r.Id, r.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> GetSitesAsync(int regionId, CancellationToken cancellationToken = default) =>
        await db.Sites.AsNoTracking()
            .Where(s => s.RegionId == regionId)
            .OrderBy(s => s.Name)
            .Select(s => new LocationOption(s.Id, s.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> GetBuildingsAsync(int siteId, CancellationToken cancellationToken = default) =>
        await db.Buildings.AsNoTracking()
            .Where(b => b.SiteId == siteId)
            .OrderBy(b => b.Name)
            .Select(b => new LocationOption(b.Id, b.Name))
            .ToListAsync(cancellationToken);
}
