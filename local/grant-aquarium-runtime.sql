DENY ALTER ON SCHEMA::[Aquarium] TO [RuntimePrincipal];
GRANT SELECT ON [Aquarium].[Users] TO [RuntimePrincipal];
GRANT UPDATE ON [Aquarium].[Users] ([MeasurementPreference], [UpdatedAtUtc], [Revision]) TO [RuntimePrincipal];
GRANT SELECT, INSERT ON [Aquarium].[Tanks] TO [RuntimePrincipal];
GRANT SELECT, INSERT ON [Aquarium].[TankAccess] TO [RuntimePrincipal];
GRANT SELECT, INSERT ON [Aquarium].[TankCreationRequests] TO [RuntimePrincipal];
GRANT INSERT ON [Aquarium].[Outbox] TO [RuntimePrincipal];
IF OBJECT_ID(N'[Aquarium].[TankParameterSelections]', N'U') IS NOT NULL
BEGIN
    GRANT SELECT, INSERT, DELETE ON [Aquarium].[TankParameterSelections] TO [RuntimePrincipal];
    GRANT UPDATE ON [Aquarium].[Tanks] ([Revision], [UpdatedAtUtc]) TO [RuntimePrincipal];
    GRANT SELECT ON [Aquarium].[ParameterDefinitions] TO [RuntimePrincipal];
    GRANT SELECT ON [Aquarium].[ParameterDefinitionRevisions] TO [RuntimePrincipal];
END;
