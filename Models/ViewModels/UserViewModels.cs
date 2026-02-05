using System.ComponentModel.DataAnnotations;

namespace OpenskyHRM.Models.ViewModels
{
    public class CreateUserViewModel
    {
        [Required]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public List<int>? RoleIds { get; set; }
    }

    public class UpdateUserViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        public string? Password { get; set; }

        public bool IsActive { get; set; } = true;

        public List<int>? RoleIds { get; set; }
    }

    public class DeleteUserViewModel
    {
        public int Id { get; set; }
    }

    public class CreateRoleViewModel
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }

    public class DeleteRoleViewModel
    {
        public int Id { get; set; }
    }

    public class EditRoleViewModel
    {
        public int RoleId { get; set; }

        [Required]
        [StringLength(100)]
        public string RoleName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public List<PermissionViewModel> Permissions { get; set; } = new();

        public List<int> SelectedPermissionIds { get; set; } = new();
    }

    public class PermissionViewModel
    {
        public int PermissionId { get; set; }
        public string PermissionName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ModuleName { get; set; }
        public string? NavigationKey { get; set; }
        public bool IsSelected { get; set; }
    }

    public class UpdateRolePermissionsViewModel
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<int> PermissionIds { get; set; } = new();
    }
}
