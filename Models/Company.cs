using System.ComponentModel.DataAnnotations;

namespace OpenskyHRM.Models;

/// <summary>
/// Company entity stored in the Master Database
/// </summary>
public class Company
{
    [Key]
    public int CompanyId { get; set; }

    [Required]
    [MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [EmailAddress]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public bool IsTrial { get; set; } = true;

    [Required]
    [MaxLength(100)]
    public string CompanyDatabaseName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Username { get; set; }

    [MaxLength(50)]
    public string? PhoneNumber { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    /// <summary>
    /// Checks if the trial period has expired (30 days)
    /// </summary>
    public bool IsTrialExpired => IsTrial && DateTime.UtcNow > CreatedDate.AddDays(30);

    /// <summary>
    /// Gets the remaining trial days
    /// </summary>
    public int RemainingTrialDays
    {
        get
        {
            if (!IsTrial) return 0;
            var remaining = (CreatedDate.AddDays(30) - DateTime.UtcNow).Days;
            return remaining > 0 ? remaining : 0;
        }
    }
}
