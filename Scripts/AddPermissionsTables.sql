-- Run this script against your company database (e.g., OpenskyHRM_yourusername_20260204)
-- This will add the Permissions and RolePermissions tables and seed the default permissions

-- Create Permissions table if not exists
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Permissions' AND schema_id = SCHEMA_ID('Administrator'))
BEGIN
    CREATE TABLE Administrator.Permissions (
        PermissionId INT IDENTITY(1,1) PRIMARY KEY,
        PermissionName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(200) NULL,
        ModuleName NVARCHAR(100) NULL,
        NavigationKey NVARCHAR(100) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        DisplayOrder INT NOT NULL DEFAULT 0,
        CONSTRAINT UQ_Permissions_Name UNIQUE (PermissionName)
    )
    PRINT 'Created Permissions table'
END
ELSE
    PRINT 'Permissions table already exists'

-- Create RolePermissions table if not exists
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'RolePermissions' AND schema_id = SCHEMA_ID('Administrator'))
BEGIN
    CREATE TABLE Administrator.RolePermissions (
        RoleId INT NOT NULL,
        PermissionId INT NOT NULL,
        CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId, PermissionId),
        CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES Administrator.Roles(RoleId) ON DELETE CASCADE,
        CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES Administrator.Permissions(PermissionId) ON DELETE CASCADE
    )
    PRINT 'Created RolePermissions table'
END
ELSE
    PRINT 'RolePermissions table already exists'

-- Insert default permissions if they don't exist
IF NOT EXISTS (SELECT 1 FROM Administrator.Permissions WHERE PermissionName = 'HR Administration')
BEGIN
    INSERT INTO Administrator.Permissions (PermissionName, Description, ModuleName, NavigationKey, IsActive, DisplayOrder)
    VALUES ('HR Administration', 'Access to HR Administration module', 'HR Administration', 'hr-administration', 1, 1)
    PRINT 'Added HR Administration permission'
END

IF NOT EXISTS (SELECT 1 FROM Administrator.Permissions WHERE PermissionName = 'Users')
BEGIN
    INSERT INTO Administrator.Permissions (PermissionName, Description, ModuleName, NavigationKey, IsActive, DisplayOrder)
    VALUES ('Users', 'Manage system users', 'HR Administration', 'hr-users', 1, 2)
    PRINT 'Added Users permission'
END

IF NOT EXISTS (SELECT 1 FROM Administrator.Permissions WHERE PermissionName = 'Manage User Roles')
BEGIN
    INSERT INTO Administrator.Permissions (PermissionName, Description, ModuleName, NavigationKey, IsActive, DisplayOrder)
    VALUES ('Manage User Roles', 'Manage user roles and permissions', 'HR Administration', 'hr-roles', 1, 3)
    PRINT 'Added Manage User Roles permission'
END

-- Assign all permissions to the first role (Admin/Administrator)
DECLARE @FirstRoleId INT
SELECT TOP 1 @FirstRoleId = RoleId FROM Administrator.Roles ORDER BY RoleId

IF @FirstRoleId IS NOT NULL
BEGIN
    -- Insert permissions for the first role if not already assigned
    INSERT INTO Administrator.RolePermissions (RoleId, PermissionId)
    SELECT @FirstRoleId, PermissionId
    FROM Administrator.Permissions p
    WHERE NOT EXISTS (
        SELECT 1 FROM Administrator.RolePermissions rp 
        WHERE rp.RoleId = @FirstRoleId AND rp.PermissionId = p.PermissionId
    )
    
    PRINT 'Assigned all permissions to the Administrator role'
END

-- Show the results
SELECT 'Permissions' as TableName, * FROM Administrator.Permissions
SELECT 'RolePermissions' as TableName, * FROM Administrator.RolePermissions

PRINT 'Done! Permissions have been added to your database.'
