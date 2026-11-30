namespace MpftClinicSpace.Web.Domain;

public class Building
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SiteId { get; set; }

    public Site Site { get; set; } = null!;
}
