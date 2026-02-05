using OpenskyHRM.Models;
using OpenskyHRM.Models.Tenant;

namespace OpenskyHRM.Services;

public interface IAuthenticationService
{
    Task<(bool Success, string Message, Company? Company, User? User)> ValidateLoginAsync(string usernameOrEmail, string password);
    Task UpdateLastLoginAsync(string companyDatabaseName, int userId);
    Task<List<string>> GetUserRolesAsync(string companyDatabaseName, int userId);
}
