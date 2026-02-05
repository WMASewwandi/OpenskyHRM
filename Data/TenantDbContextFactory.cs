using Microsoft.EntityFrameworkCore;

namespace OpenskyHRM.Data;

/// <summary>
/// Factory for creating TenantDbContext instances with dynamic connection strings
/// </summary>
public class TenantDbContextFactory
{
    private readonly string _baseConnectionString;

    public TenantDbContextFactory(IConfiguration configuration)
    {
        _baseConnectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection not found");
    }

    /// <summary>
    /// Creates a TenantDbContext for a specific company database
    /// </summary>
    public TenantDbContext CreateContext(string databaseName)
    {
        var connectionString = GetConnectionString(databaseName);
        var optionsBuilder = new DbContextOptionsBuilder<TenantDbContext>();
        optionsBuilder.UseSqlServer(connectionString);
        return new TenantDbContext(optionsBuilder.Options);
    }

    /// <summary>
    /// Gets the connection string for a specific company database
    /// </summary>
    public string GetConnectionString(string databaseName)
    {
        // Replace the database name in the connection string
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_baseConnectionString)
        {
            InitialCatalog = databaseName
        };
        return builder.ConnectionString;
    }

    /// <summary>
    /// Gets the base connection string (for master database operations)
    /// </summary>
    public string GetMasterConnectionString()
    {
        return _baseConnectionString;
    }
}
