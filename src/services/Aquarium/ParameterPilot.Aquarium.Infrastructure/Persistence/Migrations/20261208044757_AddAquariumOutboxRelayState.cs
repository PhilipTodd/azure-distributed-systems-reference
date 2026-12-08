using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParameterPilot.Aquarium.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAquariumOutboxRelayState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AttemptCount",
                schema: "Aquarium",
                table: "Outbox",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "LastFailureCode",
                schema: "Aquarium",
                table: "Outbox",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LeaseId",
                schema: "Aquarium",
                table: "Outbox",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LeaseUntilUtc",
                schema: "Aquarium",
                table: "Outbox",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextAttemptAtUtc",
                schema: "Aquarium",
                table: "Outbox",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAtUtc",
                schema: "Aquarium",
                table: "Outbox",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "QuarantinedAtUtc",
                schema: "Aquarium",
                table: "Outbox",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Outbox_OccurredAtUtc_Id",
                schema: "Aquarium",
                table: "Outbox",
                columns: new[] { "OccurredAtUtc", "Id" },
                filter: "[PublishedAtUtc] IS NULL AND [QuarantinedAtUtc] IS NULL")
                .Annotation("SqlServer:Include", new[] { "PublishedAtUtc", "QuarantinedAtUtc", "NextAttemptAtUtc", "LeaseUntilUtc" });

            migrationBuilder.Sql("""
                EXEC(N'CREATE PROCEDURE [Aquarium].[ClaimOutboxMessage]
                    @leaseId uniqueidentifier, @leaseSeconds int
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF @leaseId IS NULL OR @leaseSeconds IS NULL OR @leaseSeconds NOT BETWEEN 1 AND 120
                        THROW 51000, ''Invalid outbox lease arguments.'', 1;

                    DECLARE @now datetimeoffset = SYSUTCDATETIME();
                    ;WITH [NextMessage] AS
                    (
                        SELECT TOP (1) *
                        FROM [Aquarium].[Outbox] WITH (UPDLOCK, READPAST, READCOMMITTEDLOCK)
                        WHERE [PublishedAtUtc] IS NULL AND [QuarantinedAtUtc] IS NULL
                            AND ([NextAttemptAtUtc] IS NULL OR [NextAttemptAtUtc] <= @now)
                            AND ([LeaseUntilUtc] IS NULL OR [LeaseUntilUtc] <= @now)
                        ORDER BY [OccurredAtUtc], [Id]
                    )
                    UPDATE [NextMessage]
                    SET [LeaseId] = @leaseId, [LeaseUntilUtc] = DATEADD(second, @leaseSeconds, @now),
                        [AttemptCount] = CASE WHEN [AttemptCount] < 2147483647 THEN [AttemptCount] + 1 ELSE [AttemptCount] END
                    OUTPUT INSERTED.[Id], INSERTED.[Type], INSERTED.[Payload],
                        INSERTED.[OccurredAtUtc], INSERTED.[AttemptCount];
                END;');
                """);

            migrationBuilder.Sql("""
                EXEC(N'CREATE PROCEDURE [Aquarium].[FinishOutboxMessage]
                    @id uniqueidentifier, @leaseId uniqueidentifier, @published bit, @quarantined bit,
                    @delaySeconds int, @failureCode nvarchar(80)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF @id IS NULL OR @leaseId IS NULL OR @published IS NULL OR @quarantined IS NULL
                        OR (@published = 1 AND (@quarantined = 1 OR @delaySeconds IS NOT NULL OR @failureCode IS NOT NULL))
                        OR (@published = 0 AND @failureCode IS NULL)
                        OR (@quarantined = 1 AND @delaySeconds IS NOT NULL)
                        OR (@published = 0 AND @quarantined = 0
                            AND (@delaySeconds IS NULL OR @delaySeconds NOT BETWEEN 1 AND 900))
                        THROW 51000, ''Invalid outbox completion arguments.'', 1;

                    DECLARE @now datetimeoffset = SYSUTCDATETIME();
                    UPDATE [Aquarium].[Outbox]
                    SET [LeaseId] = NULL, [LeaseUntilUtc] = NULL,
                        [PublishedAtUtc] = CASE WHEN @published = 1 THEN @now ELSE NULL END,
                        [QuarantinedAtUtc] = CASE WHEN @quarantined = 1 THEN @now ELSE NULL END,
                        [NextAttemptAtUtc] = DATEADD(second, @delaySeconds, @now),
                        [LastFailureCode] = @failureCode
                    WHERE [Id] = @id AND [LeaseId] = @leaseId AND [LeaseUntilUtc] > @now
                        AND [PublishedAtUtc] IS NULL AND [QuarantinedAtUtc] IS NULL;
                    SELECT @@ROWCOUNT;
                END;');
                """);        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Aquarium].[Outbox] WHERE [AttemptCount] > 0)
                    THROW 51000, 'Outbox relay state exists and must be preserved before rollback.', 1;
                """);

            migrationBuilder.Sql("DROP PROCEDURE [Aquarium].[FinishOutboxMessage];");
            migrationBuilder.Sql("DROP PROCEDURE [Aquarium].[ClaimOutboxMessage];");

            migrationBuilder.DropIndex(
                name: "IX_Outbox_OccurredAtUtc_Id",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "AttemptCount",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "LastFailureCode",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "LeaseId",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "LeaseUntilUtc",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "NextAttemptAtUtc",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                schema: "Aquarium",
                table: "Outbox");

            migrationBuilder.DropColumn(
                name: "QuarantinedAtUtc",
                schema: "Aquarium",
                table: "Outbox");
        }
    }
}
