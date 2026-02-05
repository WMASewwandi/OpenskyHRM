using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Data;
using OpenskyHRM.Models;

namespace OpenskyHRM.Services;

/// <summary>
/// Service to seed existing users into the UserCompanyMappings table on startup.
/// This ensures users created before the mapping table existed can still log in.
/// </summary>
public class UserMappingSeederService
{
    private readonly MasterDbContext _masterContext;
    private readonly TenantDbContextFactory _tenantFactory;
    private readonly ILogger<UserMappingSeederService> _logger;

    public UserMappingSeederService(
        MasterDbContext masterContext,
        TenantDbContextFactory tenantFactory,
        ILogger<UserMappingSeederService> logger)
    {
        _masterContext = masterContext;
        _tenantFactory = tenantFactory;
        _logger = logger;
    }

    /// <summary>
    /// Ensures the UserCompanyMappings table exists and seeds missing mappings
    /// </summary>
    public async Task SeedUserMappingsAsync()
    {
        try
        {
            // Ensure the UserCompanyMappings table exists
            await EnsureTableExistsAsync();

            // Get all companies
            var companies = await _masterContext.Companies.ToListAsync();

            foreach (var company in companies)
            {
                await SeedCompanyUserMappingsAsync(company);
            }

            _logger.LogInformation("User mapping seeding completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding user mappings");
        }
    }

    private async Task EnsureTableExistsAsync()
    {
        try
        {
            // Check if the table exists by querying it
            _ = await _masterContext.UserCompanyMappings.AnyAsync();
        }
        catch
        {
            // Table doesn't exist, create it
            var sql = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserCompanyMappings' AND schema_id = SCHEMA_ID('Administrator'))
                BEGIN
                    CREATE TABLE [Administrator].[UserCompanyMappings] (
                        [Id] INT IDENTITY(1,1) PRIMARY KEY,
                        [Email] NVARCHAR(255) NOT NULL,
                        [Username] NVARCHAR(100) NOT NULL,
                        [CompanyId] INT NOT NULL,
                        [CreatedDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                        CONSTRAINT [FK_UserCompanyMappings_Companies] FOREIGN KEY ([CompanyId]) 
                            REFERENCES [Administrator].[Companies]([CompanyId]) ON DELETE CASCADE
                    );
                    CREATE INDEX [IX_UserCompanyMappings_Email] ON [Administrator].[UserCompanyMappings]([Email]);
                    CREATE INDEX [IX_UserCompanyMappings_Username] ON [Administrator].[UserCompanyMappings]([Username]);
                END";

            await _masterContext.Database.ExecuteSqlRawAsync(sql);
            _logger.LogInformation("Created UserCompanyMappings table");
        }
    }

    private async Task SeedCompanyUserMappingsAsync(Company company)
    {
        try
        {
            var connectionString = _tenantFactory.GetConnectionString(company.CompanyDatabaseName);
            
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            // Get all users from the tenant database
            var sql = "SELECT Email, Username FROM Administrator.Users";
            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var email = reader.GetString(0);
                var username = reader.GetString(1);

                // Check if mapping already exists
                var existingMapping = await _masterContext.UserCompanyMappings
                    .FirstOrDefaultAsync(m => m.Email.ToLower() == email.ToLower());

                if (existingMapping == null)
                {
                    // Create new mapping
                    var mapping = new UserCompanyMapping
                    {
                        Email = email,
                        Username = username,
                        CompanyId = company.CompanyId,
                        CreatedDate = DateTime.UtcNow
                    };

                    _masterContext.UserCompanyMappings.Add(mapping);
                    _logger.LogInformation("Added user mapping for {Email} in company {CompanyName}", 
                        email, company.CompanyName);
                }
            }

            await _masterContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not seed user mappings for company {CompanyName} ({Database}). Database may not exist yet.", 
                company.CompanyName, company.CompanyDatabaseName);
        }
    }
}
