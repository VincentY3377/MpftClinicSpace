namespace MpftClinicSpace.Web.Domain;

public class Site
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int RegionId { get; set; }

    public Region Region { get; set; } = null!;

    public ICollection<Building> Buildings { get; set; } = new List<Building>();
}
