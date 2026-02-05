using System.ComponentModel.DataAnnotations;

namespace OpenskyHRM.Models.ViewModels;

public class RegistrationViewModel
{
    [Required(ErrorMessage = "Username is required")]
    [MaxLength(100)]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers, and underscores")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required")]
    [MaxLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Business email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    [MaxLength(255)]
    [Display(Name = "Business Email")]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [Phone(ErrorMessage = "Please enter a valid phone number")]
    [MaxLength(50)]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Country is required")]
    [MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [MaxLength(200)]
    [Display(Name = "Company Name")]
    public string? CompanyName { get; set; }
}
