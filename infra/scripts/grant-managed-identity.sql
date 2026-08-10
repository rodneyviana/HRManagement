-- Grants the App Service managed identity least-privilege access to the HRManagement database.
--
-- Run this against the HRManagement database (not master) while signed in as the
-- Microsoft Entra administrator of the SQL logical server.
--
-- Replace <web-app-name> with the value of the SERVICE_WEB_NAME deployment output,
-- for example: app-hrmgmt-abc123def456
--
-- The identity deliberately does NOT receive db_owner or db_ddladmin. Schema changes are
-- applied out-of-band with `dotnet ef database update` by an administrator, which is why
-- runMigrationsAtStartup defaults to false.

DECLARE @appName sysname = N'<web-app-name>';
DECLARE @sql nvarchar(max);

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @appName)
BEGIN
    SET @sql = N'CREATE USER ' + QUOTENAME(@appName) + N' FROM EXTERNAL PROVIDER;';
    EXEC sp_executesql @sql;
END

SET @sql = N'ALTER ROLE db_datareader ADD MEMBER ' + QUOTENAME(@appName) + N';';
EXEC sp_executesql @sql;

SET @sql = N'ALTER ROLE db_datawriter ADD MEMBER ' + QUOTENAME(@appName) + N';';
EXEC sp_executesql @sql;

-- Uncomment only if you set runMigrationsAtStartup = true and accept that the running
-- application may alter the database schema.
-- SET @sql = N'ALTER ROLE db_ddladmin ADD MEMBER ' + QUOTENAME(@appName) + N';';
-- EXEC sp_executesql @sql;
