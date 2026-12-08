param(
    [Parameter(Mandatory)]
    [string] $ReviewedMigrationSql
)

$ErrorActionPreference = 'Stop'
$port = if ($env:PP_SQL_PORT) { [int]$env:PP_SQL_PORT } else { 1433 }
$published = docker port pp-local-sql-1 1433/tcp
if ($LASTEXITCODE -ne 0 -or $published -ne "127.0.0.1:$port") {
    throw "Start pp-local with its SQL port bound to 127.0.0.1:$port before applying migrations."
}

function Invoke-LocalSql([string] $Sql) {
    $Sql | docker exec -i pp-local-sql-1 /bin/bash -c 'export SQLCMDPASSWORD="$(cat /run/secrets/sql_password)"; exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -f 65001'
    if ($LASTEXITCODE -ne 0) { throw "Local Aquarium SQL step failed. Inspect the SQL error and migration history." }
}

Invoke-LocalSql @'
IF DB_ID(N'ReferenceProjectsDb') IS NULL
    CREATE DATABASE [ReferenceProjectsDb];
GO
USE [ReferenceProjectsDb];
GO
IF SCHEMA_ID(N'Aquarium') IS NULL
    EXEC(N'CREATE SCHEMA [Aquarium] AUTHORIZATION [dbo]');
GO
IF DATABASE_PRINCIPAL_ID(N'AquariumLocalMigrator') IS NULL
    CREATE USER [AquariumLocalMigrator] WITHOUT LOGIN;
IF DATABASE_PRINCIPAL_ID(N'AquariumLocalRuntime') IS NULL
    CREATE USER [AquariumLocalRuntime] WITHOUT LOGIN;
GRANT CREATE TABLE, CREATE PROCEDURE TO [AquariumLocalMigrator];
GRANT ALTER, REFERENCES, SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[Aquarium] TO [AquariumLocalMigrator];
DENY ALTER ON SCHEMA::[Aquarium] TO [AquariumLocalRuntime];
GO
'@

$migration = Get-Content -LiteralPath $ReviewedMigrationSql -Raw
Invoke-LocalSql ("USE [ReferenceProjectsDb];`nGO`nSET QUOTED_IDENTIFIER ON;`nSET ANSI_NULLS ON;`nSET ANSI_PADDING ON;`nSET ANSI_WARNINGS ON;`nSET ARITHABORT ON;`nSET CONCAT_NULL_YIELDS_NULL ON;`nSET NUMERIC_ROUNDABORT OFF;`nSET XACT_ABORT ON;`nGO`nEXECUTE AS USER = 'AquariumLocalMigrator';`nGO`n" + $migration + "`nGO`nREVERT;`nGO")

Invoke-LocalSql @'
USE [ReferenceProjectsDb];
GO
GRANT SELECT ON [Aquarium].[Users] TO [AquariumLocalRuntime];
GRANT UPDATE ON [Aquarium].[Users] ([MeasurementPreference], [UpdatedAtUtc], [Revision]) TO [AquariumLocalRuntime];
GRANT SELECT, INSERT ON [Aquarium].[Tanks] TO [AquariumLocalRuntime];
GRANT SELECT, INSERT ON [Aquarium].[TankAccess] TO [AquariumLocalRuntime];
GRANT SELECT, INSERT ON [Aquarium].[TankCreationRequests] TO [AquariumLocalRuntime];
GRANT INSERT ON [Aquarium].[Outbox] TO [AquariumLocalRuntime];
IF OBJECT_ID(N'[Aquarium].[TankParameterSelections]', N'U') IS NOT NULL
BEGIN
    GRANT SELECT, INSERT, DELETE ON [Aquarium].[TankParameterSelections] TO [AquariumLocalRuntime];
    GRANT UPDATE ON [Aquarium].[Tanks] ([Revision], [UpdatedAtUtc]) TO [AquariumLocalRuntime];
    GRANT SELECT ON [Aquarium].[ParameterDefinitions] TO [AquariumLocalRuntime];
    GRANT SELECT ON [Aquarium].[ParameterDefinitionRevisions] TO [AquariumLocalRuntime];
END;
IF OBJECT_ID(N'[Aquarium].[ClaimOutboxMessage]', N'P') IS NOT NULL
BEGIN
    IF DATABASE_PRINCIPAL_ID(N'AquariumLocalOutboxWorker') IS NULL
        CREATE USER [AquariumLocalOutboxWorker] WITHOUT LOGIN;
    GRANT EXECUTE ON [Aquarium].[ClaimOutboxMessage] TO [AquariumLocalOutboxWorker];
    GRANT EXECUTE ON [Aquarium].[FinishOutboxMessage] TO [AquariumLocalOutboxWorker];
END;
SELECT [MigrationId] FROM [Aquarium].[__EFMigrationsHistory];
GO
'@
