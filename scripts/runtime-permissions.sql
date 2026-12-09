-- Review and execute only in the NEW AssetControl database, using a migration/operator identity.
-- Create/login-map the dedicated runtime principal separately. Never grant sysadmin or db_owner.
IF DB_NAME() NOT LIKE N'AssetControl%' THROW 51000, 'Use a dedicated AssetControl database', 1;
IF DATABASE_PRINCIPAL_ID(N'AssetControlRuntime') IS NULL CREATE ROLE AssetControlRuntime;
GRANT SELECT, INSERT, UPDATE ON SCHEMA::dbo TO AssetControlRuntime;
DENY UPDATE, DELETE ON dbo.AuditLogs TO AssetControlRuntime;
DENY UPDATE, DELETE ON dbo.Movements TO AssetControlRuntime;
GRANT DELETE ON dbo.AspNetUserRoles TO AssetControlRuntime;
-- Example after creating a dedicated user mapped to a limited login:
-- ALTER ROLE AssetControlRuntime ADD MEMBER [assetcontrol_runtime];
