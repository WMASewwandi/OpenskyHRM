using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Data;
using OpenskyHRM.Models;
using OpenskyHRM.Models.Tenant;

namespace OpenskyHRM.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly MasterDbContext _masterContext;
    private readonly TenantDbContextFactory _tenantFactory;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        MasterDbContext masterContext,
        TenantDbContextFactory tenantFactory,
        ILogger<AuthenticationService> logger)
    {
        _masterContext = masterContext;
        _tenantFactory = tenantFactory;
        _logger = logger;
    }

    public async Task<(bool Success, string Message, Company? Company, User? User)> ValidateLoginAsync(string usernameOrEmail, string password)
    {
        try
        {
            // 1. First, try to find company by username or email in master database (for initial admin users)
            var company = await _masterContext.Companies
                .FirstOrDefaultAsync(c => 
                    (c.Username != null && c.Username.ToLower() == usernameOrEmail.ToLower()) ||
                    c.BusinessEmail.ToLower() == usernameOrEmail.ToLower());

            // 2. If not found, check UserCompanyMappings table (for users created within the system)
            if (company == null)
            {
                var userMapping = await _masterContext.UserCompanyMappings
                    .Include(m => m.Company)
                    .FirstOrDefaultAsync(m => 
                        m.Email.ToLower() == usernameOrEmail.ToLower() ||
                        m.Username.ToLower() == usernameOrEmail.ToLower());

                if (userMapping != null)
                {
                    company = userMapping.Company;
                }
            }

            if (company == null)
            {
                _logger.LogWarning("Login attempt with unknown username/email: {UsernameOrEmail}", usernameOrEmail);
                return (false, "Invalid username or password.", null, null);
            }

            // 2. Check trial status
            if (company.IsTrial && company.IsTrialExpired)
            {
                // Update trial status in database
                company.IsTrial = false;
                await _masterContext.SaveChangesAsync();

                _logger.LogWarning("Trial expired for company: {CompanyName} ({CompanyId})", 
                    company.CompanyName, company.CompanyId);
                
                return (false, "Your trial period has expired. Please contact support to continue using OpenskyHRM.", null, null);
            }

            // 3. Validate credentials in company database
            var user = await ValidateUserCredentialsAsync(company.CompanyDatabaseName, usernameOrEmail, password);

            if (user == null)
            {
                _logger.LogWarning("Invalid password for user: {UsernameOrEmail}", usernameOrEmail);
                return (false, "Invalid username or password.", null, null);
            }

            // 4. Check if user is active
            if (!user.IsActive)
            {
                _logger.LogWarning("Inactive user attempted login: {UsernameOrEmail}", usernameOrEmail);
                return (false, "Your account has been deactivated. Please contact your administrator.", null, null);
            }

            // 5. Update last login
            await UpdateLastLoginAsync(company.CompanyDatabaseName, user.UserId);

            _logger.LogInformation("Successful login for user: {Username} (Company: {CompanyName})", 
                user.Username, company.CompanyName);

            return (true, "Login successful.", company, user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login validation for: {UsernameOrEmail}", usernameOrEmail);
            return (false, "An error occurred during login. Please try again.", null, null);
        }
    }

    private async Task<User?> ValidateUserCredentialsAsync(string databaseName, string usernameOrEmail, string password)
    {
        try
        {
            var connectionString = _tenantFactory.GetConnectionString(databaseName);
            
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT UserId, FullName, Email, Username, PasswordHash, PhoneNumber, IsActive, CreatedDate, LastLoginDate
                FROM Administrator.Users
                WHERE LOWER(Username) = LOWER(@UsernameOrEmail) OR LOWER(Email) = LOWER(@UsernameOrEmail)";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UsernameOrEmail", usernameOrEmail);

            using var reader = await command.ExecuteReaderAsync();
            
            if (await reader.ReadAsync())
            {
                var passwordHash = reader.GetString(reader.GetOrdinal("PasswordHash"));
                
                // Verify password
                if (BCrypt.Net.BCrypt.Verify(password, passwordHash))
                {
                    return new User
                    {
                        UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                        FullName = reader.GetString(reader.GetOrdinal("FullName")),
                        Email = reader.GetString(reader.GetOrdinal("Email")),
                        Username = reader.GetString(reader.GetOrdinal("Username")),
                        PasswordHash = passwordHash,
                        PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber")) ? null : reader.GetString(reader.GetOrdinal("PhoneNumber")),
                        IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                        CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
                        LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate")) ? null : reader.GetDateTime(reader.GetOrdinal("LastLoginDate"))
                    };
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating credentials in database: {Database}", databaseName);
            return null;
        }
    }

    public async Task UpdateLastLoginAsync(string companyDatabaseName, int userId)
    {
        try
        {
            var connectionString = _tenantFactory.GetConnectionString(companyDatabaseName);
            
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var sql = "UPDATE Administrator.Users SET LastLoginDate = GETUTCDATE() WHERE UserId = @UserId";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating last login for user {UserId} in database {Database}", 
                userId, companyDatabaseName);
        }
    }

    public async Task<List<string>> GetUserRolesAsync(string companyDatabaseName, int userId)
    {
        var roles = new List<string>();
        
        try
        {
            var connectionString = _tenantFactory.GetConnectionString(companyDatabaseName);
            
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT r.RoleName
                FROM Administrator.UserRoles ur
                INNER JOIN Administrator.Roles r ON ur.RoleId = r.RoleId
                WHERE ur.UserId = @UserId";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            using var reader = await command.ExecuteReaderAsync();
            
            while (await reader.ReadAsync())
            {
                roles.Add(reader.GetString(0));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching roles for user {UserId} in database {Database}", 
                userId, companyDatabaseName);
        }

        return roles;
    }
}
