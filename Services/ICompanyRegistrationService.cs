using OpenskyHRM.Models;
using OpenskyHRM.Models.ViewModels;

namespace OpenskyHRM.Services;

public interface ICompanyRegistrationService
{
    Task<(bool Success, string Message, Company? Company)> RegisterCompanyAsync(RegistrationViewModel model);
    Task<bool> IsUsernameAvailableAsync(string username);
    Task<bool> IsEmailAvailableAsync(string email);
    Task<bool> IsCompanyNameAvailableAsync(string companyName);
}
