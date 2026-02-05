using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenskyHRM.Models.Tenant;

[Table("Permissions", Schema = "Administrator")]
public class Permission
{
    [Key]
    public int PermissionId { get; set; }

    [Required]
    [MaxLength(100)]
    public string PermissionName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    [MaxLength(100)]
    public string? ModuleName { get; set; }

    [MaxLength(100)]
    public string? NavigationKey { get; set; }

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; } = 0;

    // Navigation
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
