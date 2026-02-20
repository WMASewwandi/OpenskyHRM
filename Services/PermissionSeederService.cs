using Microsoft.Data.SqlClient;
using OpenskyHRM.Data;

namespace OpenskyHRM.Services;

public interface IPermissionSeederService
{
    Task SeedPermissionsAsync(string companyDatabaseName);
}

public class PermissionSeederService : IPermissionSeederService
{
    private readonly TenantDbContextFactory _tenantFactory;
    private readonly ILogger<PermissionSeederService> _logger;

    // Define all permissions here - add new modules/permissions to this list
    private static readonly List<PermissionSeed> DefaultPermissions = new()
    {
        // HR Administration Module
        new PermissionSeed("HR Administration", "Access to HR Administration module", "HR Administration", "hr-administration", 1),
        new PermissionSeed("Users", "Manage system users", "HR Administration", "hr-users", 2),
        new PermissionSeed("Manage User Roles", "Manage user roles and permissions", "HR Administration", "hr-roles", 3),
        
        // Employee Management Module
        new PermissionSeed("Employee Management", "Access to Employee Management module", "Employee Management", "employee-management", 10),
        new PermissionSeed("Employee List", "View and manage employee list", "Employee Management", "employee-list", 11),
        new PermissionSeed("My Profile", "View and edit own profile", "Employee Management", "my-profile", 12),
        new PermissionSeed("Directory", "View employee directory", "Employee Management", "directory", 13),
    };

    public PermissionSeederService(TenantDbContextFactory tenantFactory, ILogger<PermissionSeederService> logger)
    {
        _tenantFactory = tenantFactory;
        _logger = logger;
    }

    public async Task SeedPermissionsAsync(string companyDatabaseName)
    {
        try
        {
            var connectionString = _tenantFactory.GetConnectionString(companyDatabaseName);
            
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            // Check if Permissions table exists (created via migrations)
            var tableExists = await CheckTableExistsAsync(connection, "Permissions");
            
            if (!tableExists)
            {
                _logger.LogWarning("Permissions table does not exist in database: {Database}. Please run migrations.", companyDatabaseName);
                return;
            }

            // Seed permissions
            foreach (var permission in DefaultPermissions)
            {
                await UpsertPermissionAsync(connection, permission);
            }

            // Assign all permissions to the first (Admin) role if not already assigned
            await AssignPermissionsToAdminRoleAsync(connection);

            _logger.LogInformation("Permissions seeded successfully for database: {Database}", companyDatabaseName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding permissions for database: {Database}", companyDatabaseName);
        }
    }

    private async Task<bool> CheckTableExistsAsync(SqlConnection connection, string tableName)
    {
        var sql = @"SELECT COUNT(*) FROM sys.tables WHERE name = @TableName AND schema_id = SCHEMA_ID('Administrator')";
        
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TableName", tableName);
        
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    private async Task UpsertPermissionAsync(SqlConnection connection, PermissionSeed permission)
    {
        // Check if permission exists
        var checkSql = "SELECT PermissionId FROM Administrator.Permissions WHERE PermissionName = @PermissionName";
        using var checkCommand = new SqlCommand(checkSql, connection);
        checkCommand.Parameters.AddWithValue("@PermissionName", permission.PermissionName);
        
        var existingId = await checkCommand.ExecuteScalarAsync();

        if (existingId == null)
        {
            // Insert new permission
            var insertSql = @"
                INSERT INTO Administrator.Permissions (PermissionName, Description, ModuleName, NavigationKey, IsActive, DisplayOrder)
                VALUES (@PermissionName, @Description, @ModuleName, @NavigationKey, 1, @DisplayOrder)";

            using var insertCommand = new SqlCommand(insertSql, connection);
            insertCommand.Parameters.AddWithValue("@PermissionName", permission.PermissionName);
            insertCommand.Parameters.AddWithValue("@Description", permission.Description ?? (object)DBNull.Value);
            insertCommand.Parameters.AddWithValue("@ModuleName", permission.ModuleName ?? (object)DBNull.Value);
            insertCommand.Parameters.AddWithValue("@NavigationKey", permission.NavigationKey ?? (object)DBNull.Value);
            insertCommand.Parameters.AddWithValue("@DisplayOrder", permission.DisplayOrder);

            await insertCommand.ExecuteNonQueryAsync();
            _logger.LogInformation("Added permission: {Permission}", permission.PermissionName);
        }
        else
        {
            // Update existing permission (in case description or module changed)
            var updateSql = @"
                UPDATE Administrator.Permissions 
                SET Description = @Description, 
                    ModuleName = @ModuleName, 
                    NavigationKey = @NavigationKey, 
                    DisplayOrder = @DisplayOrder
                WHERE PermissionName = @PermissionName";

            using var updateCommand = new SqlCommand(updateSql, connection);
            updateCommand.Parameters.AddWithValue("@PermissionName", permission.PermissionName);
            updateCommand.Parameters.AddWithValue("@Description", permission.Description ?? (object)DBNull.Value);
            updateCommand.Parameters.AddWithValue("@ModuleName", permission.ModuleName ?? (object)DBNull.Value);
            updateCommand.Parameters.AddWithValue("@NavigationKey", permission.NavigationKey ?? (object)DBNull.Value);
            updateCommand.Parameters.AddWithValue("@DisplayOrder", permission.DisplayOrder);

            await updateCommand.ExecuteNonQueryAsync();
        }
    }

    private async Task AssignPermissionsToAdminRoleAsync(SqlConnection connection)
    {
        var sql = @"
            -- Get the first role (Admin)
            DECLARE @FirstRoleId INT
            SELECT TOP 1 @FirstRoleId = RoleId FROM Administrator.Roles ORDER BY RoleId

            IF @FirstRoleId IS NOT NULL
            BEGIN
                -- Insert permissions that are not already assigned
                INSERT INTO Administrator.RolePermissions (RoleId, PermissionId)
                SELECT @FirstRoleId, p.PermissionId
                FROM Administrator.Permissions p
                WHERE NOT EXISTS (
                    SELECT 1 FROM Administrator.RolePermissions rp 
                    WHERE rp.RoleId = @FirstRoleId AND rp.PermissionId = p.PermissionId
                )
            END";

        using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private record PermissionSeed(
        string PermissionName, 
        string? Description, 
        string? ModuleName, 
        string? NavigationKey, 
        int DisplayOrder
    );
}
