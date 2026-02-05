using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenskyHRM.Models;

/// <summary>
/// Maps user emails to their company in the master database.
/// This enables users created within a tenant to log in.
/// </summary>
public class UserCompanyMapping
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey("CompanyId")]
    public Company? Company { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
