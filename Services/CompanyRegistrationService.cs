using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Data;
using OpenskyHRM.Models;
using OpenskyHRM.Models.Tenant;
using OpenskyHRM.Models.ViewModels;

namespace OpenskyHRM.Services;

public class CompanyRegistrationService : ICompanyRegistrationService
{
    private readonly MasterDbContext _masterContext;
    private readonly TenantDbContextFactory _tenantFactory;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CompanyRegistrationService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CompanyRegistrationService(
        MasterDbContext masterContext,
        TenantDbContextFactory tenantFactory,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<CompanyRegistrationService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _masterContext = masterContext;
        _tenantFactory = tenantFactory;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<(bool Success, string Message, Company? Company)> RegisterCompanyAsync(RegistrationViewModel model)
    {
        // Validate uniqueness
        if (!await IsUsernameAvailableAsync(model.Username))
        {
            return (false, "Username is already taken. Please choose a different username.", null);
        }

        if (!await IsEmailAvailableAsync(model.BusinessEmail))
        {
            return (false, "This email is already registered. Please use a different email or login to your existing account.", null);
        }

        if (!string.IsNullOrEmpty(model.CompanyName) && !await IsCompanyNameAvailableAsync(model.CompanyName))
        {
            return (false, "Company name is already registered. Please choose a different company name.", null);
        }

        // Generate database name and password
        var databaseName = GenerateDatabaseName(model.Username);
        var defaultPassword = "Abcd@1234"; // Default first login password
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword);

        // Use transaction for rollback capability
        using var transaction = await _masterContext.Database.BeginTransactionAsync();
        
        try
        {
            // 1. Create company in master database
            var company = new Company
            {
                CompanyName = model.CompanyName ?? $"{model.FullName}'s Company",
                BusinessEmail = model.BusinessEmail,
                Username = model.Username,
                PhoneNumber = model.PhoneNumber,
                Country = model.Country,
                CreatedDate = DateTime.UtcNow,
                IsTrial = true,
                CompanyDatabaseName = databaseName
            };

            _masterContext.Companies.Add(company);
            await _masterContext.SaveChangesAsync();

            // 1b. Add initial admin user mapping to master database
            var userMapping = new UserCompanyMapping
            {
                Email = model.BusinessEmail,
                Username = model.Username,
                CompanyId = company.CompanyId,
                CreatedDate = DateTime.UtcNow
            };
            _masterContext.UserCompanyMappings.Add(userMapping);
            await _masterContext.SaveChangesAsync();

            // 2. Create company database
            await CreateCompanyDatabaseAsync(databaseName);

            // 3. Create tables in company database
            await CreateCompanyTablesAsync(databaseName);

            // 4. Insert admin user and role
            await CreateInitialUserAndRoleAsync(databaseName, model, passwordHash);

            // 5. Commit transaction
            await transaction.CommitAsync();

            // 6. Send welcome email with credentials
            var loginUrl = GetLoginUrl();
            var emailSent = await _emailService.SendWelcomeEmailAsync(
                model.BusinessEmail,
                company.CompanyName,
                model.Username,
                defaultPassword,
                loginUrl);

            if (!emailSent)
            {
                _logger.LogWarning("Welcome email could not be sent to {Email}, but registration succeeded", model.BusinessEmail);
            }

            _logger.LogInformation("Company registered successfully: {CompanyName} ({Database})", 
                company.CompanyName, databaseName);

            return (true, "Registration successful! Check your email for login credentials.", company);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register company: {Username}", model.Username);
            
            // Rollback transaction
            await transaction.RollbackAsync();

            // Try to clean up the database if it was created
            try
            {
                await DropDatabaseIfExistsAsync(databaseName);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogError(cleanupEx, "Failed to cleanup database {Database} after registration failure", databaseName);
            }

            return (false, "Registration failed. Please try again later.", null);
        }
    }

    public async Task<bool> IsUsernameAvailableAsync(string username)
    {
        return !await _masterContext.Companies
            .AnyAsync(c => c.Username != null && c.Username.ToLower() == username.ToLower());
    }

    public async Task<bool> IsEmailAvailableAsync(string email)
    {
        return !await _masterContext.Companies
            .AnyAsync(c => c.BusinessEmail.ToLower() == email.ToLower());
    }

    public async Task<bool> IsCompanyNameAvailableAsync(string companyName)
    {
        return !await _masterContext.Companies
            .AnyAsync(c => c.CompanyName.ToLower() == companyName.ToLower());
    }

    private string GenerateDatabaseName(string username)
    {
        // Sanitize username and create database name
        var sanitized = new string(username.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
        return $"OpenskyHRM_{sanitized}_{DateTime.UtcNow:yyyyMMdd}";
    }

    private string GenerateSecurePassword()
    {
        const string upperCase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lowerCase = "abcdefghjkmnpqrstuvwxyz";
        const string digits = "23456789";
        const string special = "!@#$%&*";

        var random = new Random();
        var password = new char[12];

        // Ensure at least one of each type
        password[0] = upperCase[random.Next(upperCase.Length)];
        password[1] = lowerCase[random.Next(lowerCase.Length)];
        password[2] = digits[random.Next(digits.Length)];
        password[3] = special[random.Next(special.Length)];

        // Fill the rest randomly
        var allChars = upperCase + lowerCase + digits + special;
        for (int i = 4; i < password.Length; i++)
        {
            password[i] = allChars[random.Next(allChars.Length)];
        }

        // Shuffle the password
        return new string(password.OrderBy(_ => random.Next()).ToArray());
    }

    private async Task CreateCompanyDatabaseAsync(string databaseName)
    {
        var masterConnectionString = _tenantFactory.GetMasterConnectionString();
        var builder = new SqlConnectionStringBuilder(masterConnectionString)
        {
            InitialCatalog = "master" // Connect to master to create new database
        };

        using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        var sql = $@"
            IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = @DatabaseName)
            BEGIN
                CREATE DATABASE [{databaseName}]
            END";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@DatabaseName", databaseName);
        await command.ExecuteNonQueryAsync();

        _logger.LogInformation("Created database: {Database}", databaseName);
    }

    private async Task CreateCompanyTablesAsync(string databaseName)
    {
        // Use EF Core migrations to create tables
        using var context = _tenantFactory.CreateContext(databaseName);
        await context.Database.MigrateAsync();

        _logger.LogInformation("Applied migrations to database: {Database}", databaseName);
    }

    private async Task CreateInitialUserAndRoleAsync(string databaseName, RegistrationViewModel model, string passwordHash)
    {
        using var context = _tenantFactory.CreateContext(databaseName);
        
        // Create default permissions
        var hrAdminPerm = new Permission
        {
            PermissionName = "HR Administration",
            Description = "Access to HR Administration module",
            ModuleName = "HR Administration",
            NavigationKey = "hr-administration",
            IsActive = true,
            DisplayOrder = 1
        };
        
        var usersPerm = new Permission
        {
            PermissionName = "Users",
            Description = "Manage system users",
            ModuleName = "HR Administration",
            NavigationKey = "hr-users",
            IsActive = true,
            DisplayOrder = 2
        };
        
        var rolesPerm = new Permission
        {
            PermissionName = "Manage User Roles",
            Description = "Manage user roles and permissions",
            ModuleName = "HR Administration",
            NavigationKey = "hr-roles",
            IsActive = true,
            DisplayOrder = 3
        };
        
        context.Permissions.AddRange(hrAdminPerm, usersPerm, rolesPerm);
        await context.SaveChangesAsync();
        
        // Create Admin role
        var adminRole = new Role
        {
            RoleName = "Administrator",
            Description = "Administrator with full access",
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };
        context.Roles.Add(adminRole);
        await context.SaveChangesAsync();
        
        // Assign all permissions to Admin role
        context.RolePermissions.AddRange(
            new RolePermission { RoleId = adminRole.RoleId, PermissionId = hrAdminPerm.PermissionId },
            new RolePermission { RoleId = adminRole.RoleId, PermissionId = usersPerm.PermissionId },
            new RolePermission { RoleId = adminRole.RoleId, PermissionId = rolesPerm.PermissionId }
        );
        await context.SaveChangesAsync();
        
        // Create User
        var user = new User
        {
            FullName = model.FullName,
            Email = model.BusinessEmail,
            Username = model.Username,
            PasswordHash = passwordHash,
            PhoneNumber = model.PhoneNumber,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        
        // Assign Admin role to user
        var userRole = new UserRole
        {
            UserId = user.UserId,
            RoleId = adminRole.RoleId,
            AssignedDate = DateTime.UtcNow
        };
        context.UserRoles.Add(userRole);
        await context.SaveChangesAsync();

        _logger.LogInformation("Created initial user, role and permissions in database: {Database}", databaseName);
    }

    private async Task DropDatabaseIfExistsAsync(string databaseName)
    {
        var masterConnectionString = _tenantFactory.GetMasterConnectionString();
        var builder = new SqlConnectionStringBuilder(masterConnectionString)
        {
            InitialCatalog = "master"
        };

        using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        var sql = $@"
            IF EXISTS (SELECT name FROM sys.databases WHERE name = @DatabaseName)
            BEGIN
                ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE
                DROP DATABASE [{databaseName}]
            END";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@DatabaseName", databaseName);
        await command.ExecuteNonQueryAsync();

        _logger.LogInformation("Dropped database: {Database}", databaseName);
    }

    private string GetLoginUrl()
    {
        var request = _httpContextAccessor.HttpContext?.Request;
        if (request != null)
        {
            return $"{request.Scheme}://{request.Host}/Account/Login";
        }
        return "http://localhost:5223/Account/Login";
    }
}
