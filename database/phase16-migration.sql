/* Danesh School Phase 16 - Advanced RBAC. Back up first; run once after Phase 15. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.AccessPermissions',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AccessPermissions (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AccessPermissions PRIMARY KEY, Code nvarchar(120) NOT NULL, Module nvarchar(60) NOT NULL, Action nvarchar(40) NOT NULL, NameFa nvarchar(max) NOT NULL, NameEn nvarchar(max) NOT NULL);
 CREATE UNIQUE INDEX IX_AccessPermissions_Code ON dbo.AccessPermissions(Code);
END;
IF OBJECT_ID(N'dbo.AccessRoles',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AccessRoles (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AccessRoles PRIMARY KEY, TenantId int NOT NULL CONSTRAINT DF_AccessRoles_TenantId DEFAULT(1), Name nvarchar(120) NOT NULL, Code nvarchar(60) NOT NULL, Description nvarchar(max) NULL, IsSystem bit NOT NULL, IsActive bit NOT NULL, CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL, CONSTRAINT FK_AccessRoles_Tenants FOREIGN KEY(TenantId) REFERENCES dbo.Tenants(Id));
 CREATE UNIQUE INDEX IX_AccessRoles_TenantId_Code ON dbo.AccessRoles(TenantId,Code);
END;
IF OBJECT_ID(N'dbo.AccessRolePermissions',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AccessRolePermissions (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AccessRolePermissions PRIMARY KEY, TenantId int NOT NULL CONSTRAINT DF_AccessRolePermissions_TenantId DEFAULT(1), RoleId int NOT NULL, PermissionId int NOT NULL, CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL, CONSTRAINT FK_AccessRolePermissions_Tenants FOREIGN KEY(TenantId) REFERENCES dbo.Tenants(Id), CONSTRAINT FK_AccessRolePermissions_AccessRoles FOREIGN KEY(RoleId) REFERENCES dbo.AccessRoles(Id) ON DELETE CASCADE, CONSTRAINT FK_AccessRolePermissions_AccessPermissions FOREIGN KEY(PermissionId) REFERENCES dbo.AccessPermissions(Id));
 CREATE UNIQUE INDEX IX_AccessRolePermissions_TenantId_RoleId_PermissionId ON dbo.AccessRolePermissions(TenantId,RoleId,PermissionId);
END;
IF OBJECT_ID(N'dbo.UserRoleAssignments',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.UserRoleAssignments (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserRoleAssignments PRIMARY KEY, TenantId int NOT NULL CONSTRAINT DF_UserRoleAssignments_TenantId DEFAULT(1), UserId int NOT NULL, RoleId int NOT NULL, BranchId int NULL, ExpiresAtUtc datetime2 NULL, CreatedAtUtc datetime2 NOT NULL, UpdatedAtUtc datetime2 NULL, CONSTRAINT FK_UserRoleAssignments_Tenants FOREIGN KEY(TenantId) REFERENCES dbo.Tenants(Id), CONSTRAINT FK_UserRoleAssignments_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE, CONSTRAINT FK_UserRoleAssignments_AccessRoles FOREIGN KEY(RoleId) REFERENCES dbo.AccessRoles(Id) ON DELETE CASCADE, CONSTRAINT FK_UserRoleAssignments_Branches FOREIGN KEY(BranchId) REFERENCES dbo.Branches(Id));
 CREATE UNIQUE INDEX IX_UserRoleAssignments_TenantId_UserId_RoleId_BranchId ON dbo.UserRoleAssignments(TenantId,UserId,RoleId,BranchId);
END;
COMMIT TRANSACTION;
PRINT 'Phase 16 RBAC schema created.';
