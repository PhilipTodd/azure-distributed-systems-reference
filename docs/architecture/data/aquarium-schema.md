# Aquarium schema

Aquarium owns the `Aquarium` schema in `ReferenceProjectsDb` on Azure SQL.
See the [data architecture](../data.md) for table purposes and proposed tables.

This reference covers the [migrations](../../../src/services/Aquarium/ParameterPilot.Aquarium.Infrastructure/Persistence/Migrations) through `20261208044757_AddAquariumOutboxRelayState`.
The [model snapshot](../../../src/services/Aquarium/ParameterPilot.Aquarium.Infrastructure/Persistence/Migrations/AquariumDbContextModelSnapshot.cs) describes the resulting application model.
A specific database can differ if it lacks a migration.

## Primary keys

Column order matters for composite keys. Each primary key enforces uniqueness across the listed columns.

| Table | Constraint | Key columns in order |
| --- | --- | --- |
| [Outbox](#outbox) | `PK_Outbox` | `Id` |
| [Users](#users) | `PK_Users` | `Id` |
| [Tanks](#tanks) | `PK_Tanks` | `Id` |
| [TankAccess](#tankaccess) | `PK_TankAccess` | `TankId, UserId` |
| [TankCreationRequests](#tankcreationrequests) | `PK_TankCreationRequests` | `OwnerId, Key` |
| [ParameterDefinitions](#parameterdefinitions) | `PK_ParameterDefinitions` | `Id` |
| [ParameterDefinitionRevisions](#parameterdefinitionrevisions) | `PK_ParameterDefinitionRevisions` | `DefinitionId, Revision` |
| [TankParameterSelections](#tankparameterselections) | `PK_TankParameterSelections` | `TankId, ParameterDefinitionId` |

## Foreign keys

Each child row references one parent. The last column describes the delete rule.

With `Restrict`, SQL blocks a delete if child rows exist. With `Cascade`, SQL deletes the child rows with the parent.

| Constraint | Child column | Parent column | Delete action |
| --- | --- | --- | --- |
| `FK_Tanks_Users_OwnerUserId` | `Tanks.OwnerUserId` | `Users.Id` | Restrict |
| `FK_TankAccess_Tanks_TankId` | `TankAccess.TankId` | `Tanks.Id` | Cascade |
| `FK_TankAccess_Users_UserId` | `TankAccess.UserId` | `Users.Id` | Restrict |
| `FK_TankCreationRequests_Tanks_TankId` | `TankCreationRequests.TankId` | `Tanks.Id` | Cascade |
| `FK_ParameterDefinitionRevisions_ParameterDefinitions_DefinitionId` | `ParameterDefinitionRevisions.DefinitionId` | `ParameterDefinitions.Id` | Restrict |
| `FK_TankParameterSelections_ParameterDefinitions_ParameterDefinitionId` | `TankParameterSelections.ParameterDefinitionId` | `ParameterDefinitions.Id` | Restrict |
| `FK_TankParameterSelections_Tanks_TankId` | `TankParameterSelections.TankId` | `Tanks.Id` | Cascade |

`TankCreationRequests.OwnerId` forms part of the primary key. It has no foreign key to `Users`.
A tank selects a definition by ID. The tank can use a later revision of the same definition.

## Unique constraints and indexes

The migrations define no separate `UNIQUE` constraints. Two unique indexes enforce additional rules.
A tenant and object ID pair identifies at most one user. A tank can have at most one creation request.

| Table | Index | Key columns in order | Unique |
| --- | --- | --- | --- |
| `Users` | `IX_Users_TenantId_ObjectId` | `TenantId, ObjectId` | Yes |
| `Tanks` | `IX_Tanks_OwnerUserId` | `OwnerUserId` | No |
| `TankAccess` | `IX_TankAccess_UserId` | `UserId` | No |
| `TankCreationRequests` | `IX_TankCreationRequests_TankId` | `TankId` | Yes |
| `TankParameterSelections` | `IX_TankParameterSelections_ParameterDefinitionId` | `ParameterDefinitionId` | No |
| `Outbox` | `IX_Outbox_OccurredAtUtc_Id` | `OccurredAtUtc, Id` | No |

The outbox index filters rows with `[PublishedAtUtc] IS NULL AND [QuarantinedAtUtc] IS NULL`.
It includes `PublishedAtUtc`, `QuarantinedAtUtc`, `NextAttemptAtUtc` and `LeaseUntilUtc` as nonkey columns.
The relay checks the retry time and lease expiry before it claims a message.

## Application columns

The tables show SQL types and whether each column permits `NULL`.
The migration sets the default for `Outbox.AttemptCount` to zero.

### Users

| Column | SQL type | Nullable |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | No |
| `TenantId` | `nvarchar(64)` | No |
| `ObjectId` | `nvarchar(64)` | No |
| `MeasurementPreference` | `int` | Yes |
| `CreatedAtUtc` | `datetimeoffset` | No |
| `UpdatedAtUtc` | `datetimeoffset` | No |
| `Revision` | `int` | No |

### Tanks

| Column | SQL type | Nullable |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | No |
| `OwnerUserId` | `uniqueidentifier` | No |
| `Name` | `nvarchar(200)` | No |
| `WaterType` | `int` | No |
| `TimeZone` | `nvarchar(100)` | No |
| `VolumeAmount` | `decimal(13,6)` | Yes |
| `VolumeUnit` | `int` | Yes |
| `CreatedAtUtc` | `datetimeoffset` | No |
| `UpdatedAtUtc` | `datetimeoffset` | No |
| `Revision` | `int` | No |

### TankAccess

| Column | SQL type | Nullable |
| --- | --- | --- |
| `TankId` | `uniqueidentifier` | No |
| `UserId` | `uniqueidentifier` | No |
| `Role` | `int` | No |
| `GrantedAtUtc` | `datetimeoffset` | No |

### TankCreationRequests

| Column | SQL type | Nullable |
| --- | --- | --- |
| `OwnerId` | `uniqueidentifier` | No |
| `Key` | `varbinary(256)` | No |
| `TankId` | `uniqueidentifier` | No |
| `Fingerprint` | `nvarchar(max)` | No |
| `CreatedAtUtc` | `datetimeoffset` | No |

### ParameterDefinitions

| Column | SQL type | Nullable |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | No |
| `IsActive` | `bit` | No |

### ParameterDefinitionRevisions

| Column | SQL type | Nullable |
| --- | --- | --- |
| `DefinitionId` | `uniqueidentifier` | No |
| `Revision` | `int` | No |
| `RulesJson` | `nvarchar(max)` | No |

### TankParameterSelections

| Column | SQL type | Nullable |
| --- | --- | --- |
| `TankId` | `uniqueidentifier` | No |
| `ParameterDefinitionId` | `uniqueidentifier` | No |
| `SelectedAtUtc` | `datetimeoffset` | No |

### Outbox

| Column | SQL type | Nullable |
| --- | --- | --- |
| `Id` | `uniqueidentifier` | No |
| `Type` | `nvarchar(100)` | No |
| `Payload` | `nvarchar(max)` | No |
| `OccurredAtUtc` | `datetimeoffset` | No |
| `AttemptCount` | `int` | No |
| `LastFailureCode` | `nvarchar(80)` | Yes |
| `LeaseId` | `uniqueidentifier` | Yes |
| `LeaseUntilUtc` | `datetimeoffset` | Yes |
| `NextAttemptAtUtc` | `datetimeoffset` | Yes |
| `PublishedAtUtc` | `datetimeoffset` | Yes |
| `QuarantinedAtUtc` | `datetimeoffset` | Yes |

## Migration history

[The database context](../../../src/services/Aquarium/ParameterPilot.Aquarium.Infrastructure/Persistence/AquariumDbContext.cs) places `__EFMigrationsHistory` in the `Aquarium` schema.
Entity Framework Core manages this table separately from the eight application tables.
Its standard SQL Server schema uses `MigrationId` as the primary key.

| Column | SQL type | Nullable |
| --- | --- | --- |
| `MigrationId` | `nvarchar(150)` | No |
| `ProductVersion` | `nvarchar(32)` | No |
