using System.ComponentModel.DataAnnotations;

namespace MpftClinicSpace.Web.ViewModels;

public sealed class LoginViewModel
{
    /// <summary>Users sign in with their email address, which is stored as their username.</summary>
    [Required(ErrorMessage = "Enter your email address")]
    [StringLength(100)]
    [Display(Name = "Email address")]
    public string? Username { get; set; }

    [Required(ErrorMessage = "Enter your password")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    public string? ReturnUrl { get; set; }
}
