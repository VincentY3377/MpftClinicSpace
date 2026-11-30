using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MpftClinicSpace.Web.ViewModels;

/// <summary>
/// The new request form. Format rules are checked here; business rules (dates in the
/// future, building belongs to site) are checked in RequestService so they also apply
/// to any other caller.
/// </summary>
public sealed class CreateRequestViewModel
{
    // Display only. Always loaded from the signed-in user's account, never from the form.
    [BindNever, ValidateNever]
    public string RequesterName { get; set; } = string.Empty;

    [BindNever, ValidateNever]
    public string RequesterEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a cost code")]
    [RegularExpression("^[A-Za-z0-9-]{3,20}$", ErrorMessage = "Cost code must be 3 to 20 letters, numbers or hyphens")]
    [Display(Name = "Cost code")]
    public string? CostCode { get; set; }

    [Required(ErrorMessage = "Enter the budget holder's name")]
    [StringLength(100, ErrorMessage = "Budget holder name must be 100 characters or fewer")]
    [Display(Name = "Budget holder name")]
    public string? BudgetHolderName { get; set; }

    [Required(ErrorMessage = "Enter the budget holder's email address")]
    [EmailAddress(ErrorMessage = "Enter an email address in the correct format, like name@nhs.net")]
    [StringLength(254)]
    [Display(Name = "Budget holder email address")]
    public string? BudgetHolderEmail { get; set; }

    [Required(ErrorMessage = "Select a region")]
    [Display(Name = "Region")]
    public int? RegionId { get; set; }

    [Required(ErrorMessage = "Select a site")]
    [Display(Name = "Site")]
    public int? SiteId { get; set; }

    [Required(ErrorMessage = "Select a building")]
    [Display(Name = "Building")]
    public int? BuildingId { get; set; }

    [Required(ErrorMessage = "Enter the start date and time")]
    [Display(Name = "Start date and time")]
    public DateTime? StartDateTime { get; set; }

    [Required(ErrorMessage = "Enter the end date and time")]
    [Display(Name = "End date and time")]
    public DateTime? EndDateTime { get; set; }

    [Required(ErrorMessage = "Select whether a sink is required")]
    public bool? SinkRequired { get; set; }

    [Required(ErrorMessage = "Select whether a clinical couch is required")]
    public bool? ClinicalCouchRequired { get; set; }

    [StringLength(1000, ErrorMessage = "Other requirements must be 1000 characters or fewer")]
    [Display(Name = "Other requirements (optional)")]
    public string? AdditionalRequirements { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the terms and conditions")]
    public bool AcceptTerms { get; set; }

    [BindNever, ValidateNever]
    public IReadOnlyList<SelectListItem> Regions { get; set; } = [];

    [BindNever, ValidateNever]
    public IReadOnlyList<SelectListItem> Sites { get; set; } = [];

    [BindNever, ValidateNever]
    public IReadOnlyList<SelectListItem> Buildings { get; set; } = [];
}
