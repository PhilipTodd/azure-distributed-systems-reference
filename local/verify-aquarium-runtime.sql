-- Run as the real local API login. This batch makes no data changes.
SET NOCOUNT ON;
IF DB_NAME() <> 'ReferenceProjectsDb' OR ORIGINAL_LOGIN() <> 'AquariumLocalRuntime'
    OR USER_NAME() <> 'AquariumLocalApi' OR SCHEMA_NAME() <> 'Aquarium'
    OR HAS_DBACCESS('ParameterPilotLocalBootstrap') = 1
    THROW 51000, 'Unexpected local SQL identity.', 1;

IF EXISTS (SELECT 1 FROM sys.fn_my_permissions(NULL, 'SERVER')
           WHERE permission_name IN ('CONTROL SERVER', 'ALTER ANY LOGIN', 'CREATE ANY DATABASE'))
    OR EXISTS (SELECT 1 FROM sys.fn_my_permissions(NULL, 'DATABASE')
               WHERE permission_name IN ('CONTROL', 'ALTER ANY USER', 'ALTER ANY ROLE',
                                         'ALTER ANY SCHEMA', 'CREATE TABLE', 'CREATE PROCEDURE'))
    OR HAS_PERMS_BY_NAME('Aquarium', 'SCHEMA', 'ALTER') = 1
    THROW 51000, 'Local API has administrative permissions.', 1;

IF EXISTS (
    SELECT 1 FROM (VALUES
        ('Users', 'SELECT', 1), ('Users', 'INSERT', 0), ('Users', 'DELETE', 0),
        ('Tanks', 'SELECT', 1), ('Tanks', 'INSERT', 1), ('TankAccess', 'SELECT', 1),
        ('TankAccess', 'INSERT', 1), ('TankCreationRequests', 'SELECT', 1),
        ('TankCreationRequests', 'INSERT', 1), ('ParameterDefinitions', 'SELECT', 1),
        ('ParameterDefinitionRevisions', 'SELECT', 1), ('TankParameterSelections', 'SELECT', 1),
        ('TankParameterSelections', 'INSERT', 1), ('TankParameterSelections', 'DELETE', 1),
        ('Outbox', 'INSERT', 1), ('Outbox', 'SELECT', 0), ('Outbox', 'UPDATE', 0),
        ('__EFMigrationsHistory', 'INSERT', 0), ('__EFMigrationsHistory', 'UPDATE', 0),
        ('__EFMigrationsHistory', 'DELETE', 0), ('ClaimOutboxMessage', 'EXECUTE', 0),
        ('FinishOutboxMessage', 'EXECUTE', 0)
    ) AS checks(object_name, permission_name, expected)
    WHERE ISNULL(HAS_PERMS_BY_NAME('Aquarium.' + object_name, 'OBJECT', permission_name), 0) <> expected
)
    THROW 51000, 'Unexpected API object permissions.', 1;

IF HAS_PERMS_BY_NAME('Aquarium.Users', 'OBJECT', 'UPDATE', 'MeasurementPreference', 'COLUMN') <> 1
    OR HAS_PERMS_BY_NAME('Aquarium.Users', 'OBJECT', 'UPDATE', 'TenantId', 'COLUMN') = 1
    OR HAS_PERMS_BY_NAME('Aquarium.Users', 'OBJECT', 'UPDATE', 'ObjectId', 'COLUMN') = 1
    OR EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0 AND schema_id <> SCHEMA_ID('Aquarium'))
    THROW 51000, 'Unexpected API column or cross-schema access.', 1;
