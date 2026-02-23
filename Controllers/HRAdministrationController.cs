using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Data;
using OpenskyHRM.Models;
using OpenskyHRM.Models.Tenant;
using OpenskyHRM.Models.ViewModels;

namespace OpenskyHRM.Controllers
{
    public class HRAdministrationController : Controller
    {
        private readonly TenantDbContextFactory _tenantDbContextFactory;
        private readonly MasterDbContext _masterContext;

        public HRAdministrationController(TenantDbContextFactory tenantDbContextFactory, MasterDbContext masterContext)
        {
            _tenantDbContextFactory = tenantDbContextFactory;
            _masterContext = masterContext;
        }

        public IActionResult Index()
        {
            // Check if user is logged in
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("CompanyId")))
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers(int page = 1, int pageSize = 10)
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                if (string.IsNullOrEmpty(companyDbName))
                {
                    return Json(new { success = false, message = "Session expired - no database name" });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);
                
                // Get total count
                var totalCount = await context.Users.CountAsync();
                
                if (totalCount == 0)
                {
                    return Json(new { success = true, data = new List<object>(), totalCount = 0, page, pageSize, totalPages = 0 });
                }
                
                var minUserId = await context.Users.MinAsync(u => u.UserId);
                
                // Get users with pagination
                var usersWithRoles = await context.Users
                    .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                    .OrderBy(u => u.UserId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();
                
                var users = usersWithRoles.Select(u => new
                {
                    Id = u.UserId,
                    u.Username,
                    u.Email,
                    u.FullName,
                    u.IsActive,
                    u.CreatedDate,
                    Roles = u.UserRoles?.Select(ur => ur.Role?.RoleName ?? "").Where(r => !string.IsNullOrEmpty(r)).ToList() ?? new List<string>(),
                    IsFirstUser = u.UserId == minUserId
                }).ToList();

                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return Json(new { success = true, data = users, totalCount, page, pageSize, totalPages });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetRoles(int page = 1, int pageSize = 10)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return Json(new { success = false, message = "Session expired" });
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);
            
            var totalCount = await context.Roles.CountAsync();
            
            var roles = await context.Roles
                .OrderBy(r => r.RoleName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new { Id = r.RoleId, Name = r.RoleName, r.Description })
                .ToListAsync();

            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            return Json(new { success = true, data = roles, totalCount, page, pageSize, totalPages });
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Invalid data" });
            }

            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            var companyIdStr = HttpContext.Session.GetString("CompanyId");
            if (string.IsNullOrEmpty(companyDbName) || string.IsNullOrEmpty(companyIdStr))
            {
                return Json(new { success = false, message = "Session expired" });
            }

            var companyId = int.Parse(companyIdStr);

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            // Check if username exists in tenant database (case-insensitive)
            if (await context.Users.AnyAsync(u => u.Username.ToLower() == model.Username.ToLower()))
            {
                return Json(new { success = false, message = "Username already exists" });
            }

            // Check if email exists in tenant database (case-insensitive)
            if (await context.Users.AnyAsync(u => u.Email.ToLower() == model.Email.ToLower()))
            {
                return Json(new { success = false, message = "Email already exists" });
            }

            // Check if email or username already exists in master database mappings (for login uniqueness)
            if (await _masterContext.UserCompanyMappings.AnyAsync(m => m.Email.ToLower() == model.Email.ToLower()))
            {
                return Json(new { success = false, message = "Email is already registered in another company" });
            }

            if (await _masterContext.UserCompanyMappings.AnyAsync(m => m.Username.ToLower() == model.Username.ToLower()))
            {
                return Json(new { success = false, message = "Username is already registered in another company" });
            }

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                FullName = model.FullName,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                IsActive = model.IsActive,
                CreatedDate = DateTime.UtcNow
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();

            // Add user roles
            if (model.RoleIds != null && model.RoleIds.Any())
            {
                foreach (var roleId in model.RoleIds)
                {
                    context.UserRoles.Add(new UserRole
                    {
                        UserId = user.UserId,
                        RoleId = roleId
                    });
                }
                await context.SaveChangesAsync();
            }

            // Add user mapping to master database for login functionality
            var userMapping = new UserCompanyMapping
            {
                Email = model.Email,
                Username = model.Username,
                CompanyId = companyId,
                CreatedDate = DateTime.UtcNow
            };
            _masterContext.UserCompanyMappings.Add(userMapping);
            await _masterContext.SaveChangesAsync();

            return Json(new { success = true, message = "User created successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateUser([FromBody] UpdateUserViewModel model)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return Json(new { success = false, message = "Session expired" });
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            var user = await context.Users.FindAsync(model.Id);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            // Check if username exists for other users (case-insensitive)
            if (await context.Users.AnyAsync(u => u.Username.ToLower() == model.Username.ToLower() && u.UserId != model.Id))
            {
                return Json(new { success = false, message = "Username already exists" });
            }

            // Check if new username already exists in master database mappings for other users
            if (user.Username.ToLower() != model.Username.ToLower())
            {
                if (await _masterContext.UserCompanyMappings.AnyAsync(m => 
                    m.Username.ToLower() == model.Username.ToLower() && 
                    m.Email.ToLower() != user.Email.ToLower()))
                {
                    return Json(new { success = false, message = "Username is already registered in another company" });
                }
            }

            var oldUsername = user.Username;
            user.Username = model.Username;
            user.FullName = model.FullName;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrEmpty(model.Password))
            {
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
            }

            // Update roles
            var existingRoles = context.UserRoles.Where(ur => ur.UserId == user.UserId);
            context.UserRoles.RemoveRange(existingRoles);

            if (model.RoleIds != null && model.RoleIds.Any())
            {
                foreach (var roleId in model.RoleIds)
                {
                    context.UserRoles.Add(new UserRole
                    {
                        UserId = user.UserId,
                        RoleId = roleId
                    });
                }
            }

            await context.SaveChangesAsync();

            // Update user mapping in master database if username changed
            if (oldUsername.ToLower() != model.Username.ToLower())
            {
                var userMapping = await _masterContext.UserCompanyMappings
                    .FirstOrDefaultAsync(m => m.Email.ToLower() == user.Email.ToLower());
                if (userMapping != null)
                {
                    userMapping.Username = model.Username;
                    await _masterContext.SaveChangesAsync();
                }
            }

            return Json(new { success = true, message = "User updated successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser([FromBody] DeleteUserViewModel model)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return Json(new { success = false, message = "Session expired" });
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            // Check if this is the first user
            var firstUserId = await context.Users.MinAsync(u => u.UserId);
            if (model.Id == firstUserId)
            {
                return Json(new { success = false, message = "Cannot delete the primary administrator" });
            }

            var user = await context.Users.FindAsync(model.Id);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            // Remove user mapping from master database
            var userMapping = await _masterContext.UserCompanyMappings
                .FirstOrDefaultAsync(m => m.Email.ToLower() == user.Email.ToLower());
            if (userMapping != null)
            {
                _masterContext.UserCompanyMappings.Remove(userMapping);
                await _masterContext.SaveChangesAsync();
            }

            // Remove user roles first
            var userRoles = context.UserRoles.Where(ur => ur.UserId == user.UserId);
            context.UserRoles.RemoveRange(userRoles);

            context.Users.Remove(user);
            await context.SaveChangesAsync();

            return Json(new { success = true, message = "User deleted successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleViewModel model)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return Json(new { success = false, message = "Session expired" });
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            // Check if role name exists (case-insensitive)
            if (await context.Roles.AnyAsync(r => r.RoleName.ToLower() == model.Name.ToLower()))
            {
                return Json(new { success = false, message = "Role name already exists" });
            }

            var role = new Role
            {
                RoleName = model.Name,
                Description = model.Description
            };

            context.Roles.Add(role);
            await context.SaveChangesAsync();

            return Json(new { success = true, message = "Role created successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRole([FromBody] DeleteRoleViewModel model)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return Json(new { success = false, message = "Session expired" });
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            var role = await context.Roles.FindAsync(model.Id);
            if (role == null)
            {
                return Json(new { success = false, message = "Role not found" });
            }

            // Check if this is the default created role (first role or Administrator/Admin)
            var firstRoleId = await context.Roles.MinAsync(r => r.RoleId);
            var isDefaultRole = role.RoleId == firstRoleId || 
                                role.RoleName.ToLower() == "administrator" || 
                                role.RoleName.ToLower() == "admin";
            
            if (isDefaultRole)
            {
                return Json(new { success = false, message = "Cannot delete the default Administrator role" });
            }

            // Check if role is assigned to any users
            if (await context.UserRoles.AnyAsync(ur => ur.RoleId == model.Id))
            {
                return Json(new { success = false, message = "Cannot delete role that is assigned to users" });
            }

            context.Roles.Remove(role);
            await context.SaveChangesAsync();

            return Json(new { success = true, message = "Role deleted successfully" });
        }

        [HttpGet]
        public async Task<IActionResult> EditRole(int id)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return RedirectToAction("Login", "Account");
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            var role = await context.Roles.FirstOrDefaultAsync(r => r.RoleId == id);

            if (role == null)
            {
                return RedirectToAction("Index");
            }

            // Try to get permissions, handle if table doesn't exist
            var allPermissions = new List<Permission>();
            var selectedPermissionIds = new List<int>();
            
            try
            {
                allPermissions = await context.Permissions
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.DisplayOrder)
                    .ToListAsync();

                selectedPermissionIds = await context.RolePermissions
                    .Where(rp => rp.RoleId == id)
                    .Select(rp => rp.PermissionId)
                    .ToListAsync();
            }
            catch
            {
                // Permissions table doesn't exist in legacy database
            }

            var model = new EditRoleViewModel
            {
                RoleId = role.RoleId,
                RoleName = role.RoleName,
                Description = role.Description,
                SelectedPermissionIds = selectedPermissionIds,
                Permissions = allPermissions.Select(p => new PermissionViewModel
                {
                    PermissionId = p.PermissionId,
                    PermissionName = p.PermissionName,
                    Description = p.Description,
                    ModuleName = p.ModuleName,
                    NavigationKey = p.NavigationKey,
                    IsSelected = selectedPermissionIds.Contains(p.PermissionId)
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole(EditRoleViewModel model)
        {
            var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
            if (string.IsNullOrEmpty(companyDbName))
            {
                return RedirectToAction("Login", "Account");
            }

            using var context = _tenantDbContextFactory.CreateContext(companyDbName);

            var role = await context.Roles.FirstOrDefaultAsync(r => r.RoleId == model.RoleId);

            if (role == null)
            {
                return RedirectToAction("Index");
            }

            // Check if role name is being changed and if new name already exists (case-insensitive)
            if (role.RoleName.ToLower() != model.RoleName.ToLower())
            {
                if (await context.Roles.AnyAsync(r => r.RoleName.ToLower() == model.RoleName.ToLower() && r.RoleId != model.RoleId))
                {
                    ModelState.AddModelError("RoleName", "Role name already exists");
                    
                    // Reload permissions for the view
                    try
                    {
                        var allPerms = await context.Permissions.Where(p => p.IsActive).OrderBy(p => p.DisplayOrder).ToListAsync();
                        model.Permissions = allPerms.Select(p => new PermissionViewModel
                        {
                            PermissionId = p.PermissionId,
                            PermissionName = p.PermissionName,
                            Description = p.Description,
                            ModuleName = p.ModuleName,
                            NavigationKey = p.NavigationKey,
                            IsSelected = model.SelectedPermissionIds?.Contains(p.PermissionId) ?? false
                        }).ToList();
                    }
                    catch
                    {
                        model.Permissions = new List<PermissionViewModel>();
                    }
                    
                    return View(model);
                }
            }

            // Update role properties
            role.RoleName = model.RoleName;
            role.Description = model.Description;

            // Update permissions (only if table exists)
            try
            {
                var existingRolePerms = await context.RolePermissions.Where(rp => rp.RoleId == role.RoleId).ToListAsync();
                context.RolePermissions.RemoveRange(existingRolePerms);

                if (model.SelectedPermissionIds != null && model.SelectedPermissionIds.Any())
                {
                    foreach (var permissionId in model.SelectedPermissionIds)
                    {
                        context.RolePermissions.Add(new RolePermission
                        {
                            RoleId = role.RoleId,
                            PermissionId = permissionId
                        });
                    }
                }
            }
            catch
            {
                // Permissions table doesn't exist in legacy database - skip permission updates
            }

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Role updated successfully";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> GetPermissions()
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                if (string.IsNullOrEmpty(companyDbName))
                {
                    return Json(new { success = false, message = "Session expired" });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);

                var permissions = await context.Permissions
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.DisplayOrder)
                    .Select(p => new
                    {
                        p.PermissionId,
                        p.PermissionName,
                        p.Description,
                        p.ModuleName,
                        p.NavigationKey
                    })
                    .ToListAsync();

                return Json(new { success = true, data = permissions });
            }
            catch
            {
                // If Permissions table doesn't exist, return empty list
                return Json(new { success = true, data = new List<object>() });
            }
        }

        [HttpGet]
        public async Task<IActionResult> CheckPermission(string navigationKey)
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                var userId = HttpContext.Session.GetString("UserId");

                if (string.IsNullOrEmpty(companyDbName) || string.IsNullOrEmpty(userId))
                {
                    // If no session, allow access (will be redirected to login)
                    return Json(new { hasPermission = true });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);

                // Check if Permissions table exists by trying to query it
                try
                {
                    var permissionsExist = await context.Permissions.AnyAsync();
                }
                catch
                {
                    // If Permissions table doesn't exist, allow all access (legacy database)
                    return Json(new { hasPermission = true });
                }

                // Get user's roles
                var userRoleIds = await context.UserRoles
                    .Where(ur => ur.UserId == int.Parse(userId))
                    .Select(ur => ur.RoleId)
                    .ToListAsync();

                if (!userRoleIds.Any())
                {
                    return Json(new { hasPermission = true });
                }

                // Check if any permissions are configured
                var hasAnyPermissions = await context.RolePermissions.AnyAsync();
                if (!hasAnyPermissions)
                {
                    // If no permissions are configured, allow all access
                    return Json(new { hasPermission = true });
                }

                // Check if any of the user's roles have the required permission
                var hasPermission = await context.RolePermissions
                    .Include(rp => rp.Permission)
                    .AnyAsync(rp => userRoleIds.Contains(rp.RoleId) && 
                                   rp.Permission.NavigationKey == navigationKey &&
                                   rp.Permission.IsActive);

                return Json(new { hasPermission });
            }
            catch
            {
                // If any error occurs, allow access (fail open for legacy databases)
                return Json(new { hasPermission = true });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetUserPermissions()
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                var userId = HttpContext.Session.GetString("UserId");

                if (string.IsNullOrEmpty(companyDbName) || string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, permissions = new List<string>() });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);

                // Check if tables exist
                try
                {
                    var _ = await context.Permissions.AnyAsync();
                }
                catch
                {
                    // Legacy database - return all permissions
                    return Json(new { success = true, permissions = new[] { "hr-administration", "hr-users", "hr-roles", "employee-management", "employee-list", "my-profile", "directory" } });
                }

                // Get user's roles
                var userRoleIds = await context.UserRoles
                    .Where(ur => ur.UserId == int.Parse(userId))
                    .Select(ur => ur.RoleId)
                    .ToListAsync();

                if (!userRoleIds.Any())
                {
                    return Json(new { success = true, permissions = new List<string>() });
                }

                // Check if any permissions are configured
                var hasAnyPermissions = await context.RolePermissions.AnyAsync();
                if (!hasAnyPermissions)
                {
                    // No permissions configured - allow all
                    return Json(new { success = true, permissions = new[] { "hr-administration", "hr-users", "hr-roles", "employee-management", "employee-list", "my-profile", "directory" } });
                }

                // Get all permission keys for the user's roles
                var permissions = await context.RolePermissions
                    .Include(rp => rp.Permission)
                    .Where(rp => userRoleIds.Contains(rp.RoleId) && rp.Permission.IsActive)
                    .Select(rp => rp.Permission.NavigationKey)
                    .Distinct()
                    .ToListAsync();

                return Json(new { success = true, permissions });
            }
            catch
            {
                // Fail open for legacy databases
                return Json(new { success = true, permissions = new[] { "hr-administration", "hr-users", "hr-roles", "employee-management", "employee-list", "my-profile", "directory" } });
            }
        }
    }
}
