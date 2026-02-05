using System.ComponentModel.DataAnnotations;

namespace OpenskyHRM.Models.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Username or email is required")]
    [Display(Name = "Username or Email")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = false;

    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; set; }
}
