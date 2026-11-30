using System.ComponentModel.DataAnnotations;
using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Web.ViewModels;

public sealed class DecisionInputModel
{
    [Required(ErrorMessage = "Choose whether to accept or reject the request")]
    public RequestDecision? Decision { get; set; }

    [StringLength(1000, ErrorMessage = "The reason must be 1000 characters or fewer")]
    [Display(Name = "Reason or notes")]
    public string? Reason { get; set; }

    /// <summary>The version of the request the administrator was looking at.</summary>
    public Guid ConcurrencyStamp { get; set; }
}
