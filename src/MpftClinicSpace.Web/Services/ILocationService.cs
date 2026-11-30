namespace MpftClinicSpace.Web.Services;

public interface ILocationService
{
    Task<IReadOnlyList<LocationOption>> GetRegionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LocationOption>> GetSitesAsync(int regionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LocationOption>> GetBuildingsAsync(int siteId, CancellationToken cancellationToken = default);
}
