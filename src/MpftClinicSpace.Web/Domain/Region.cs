namespace MpftClinicSpace.Web.Domain;

public class Region
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<Site> Sites { get; set; } = new List<Site>();
}
