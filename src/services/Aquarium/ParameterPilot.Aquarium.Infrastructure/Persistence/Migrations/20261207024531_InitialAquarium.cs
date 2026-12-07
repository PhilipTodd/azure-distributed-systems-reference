using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParameterPilot.Aquarium.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialAquarium : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Aquarium");

            migrationBuilder.CreateTable(
                name: "Outbox",
                schema: "Aquarium",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Outbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "Aquarium",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ObjectId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    MeasurementPreference = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tanks",
                schema: "Aquarium",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WaterType = table.Column<int>(type: "int", nullable: false),
                    TimeZone = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VolumeAmount = table.Column<decimal>(type: "decimal(13,6)", precision: 13, scale: 6, nullable: true),
                    VolumeUnit = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tanks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tanks_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalSchema: "Aquarium",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TankAccess",
                schema: "Aquarium",
                columns: table => new
                {
                    TankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    GrantedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TankAccess", x => new { x.TankId, x.UserId });
                    table.ForeignKey(
                        name: "FK_TankAccess_Tanks_TankId",
                        column: x => x.TankId,
                        principalSchema: "Aquarium",
                        principalTable: "Tanks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TankAccess_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "Aquarium",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TankCreationRequests",
                schema: "Aquarium",
                columns: table => new
                {
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<byte[]>(type: "varbinary(256)", maxLength: 256, nullable: false),
                    TankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TankCreationRequests", x => new { x.OwnerId, x.Key });
                    table.ForeignKey(
                        name: "FK_TankCreationRequests_Tanks_TankId",
                        column: x => x.TankId,
                        principalSchema: "Aquarium",
                        principalTable: "Tanks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TankAccess_UserId",
                schema: "Aquarium",
                table: "TankAccess",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TankCreationRequests_TankId",
                schema: "Aquarium",
                table: "TankCreationRequests",
                column: "TankId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tanks_OwnerUserId",
                schema: "Aquarium",
                table: "Tanks",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId_ObjectId",
                schema: "Aquarium",
                table: "Users",
                columns: new[] { "TenantId", "ObjectId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Outbox",
                schema: "Aquarium");

            migrationBuilder.DropTable(
                name: "TankAccess",
                schema: "Aquarium");

            migrationBuilder.DropTable(
                name: "TankCreationRequests",
                schema: "Aquarium");

            migrationBuilder.DropTable(
                name: "Tanks",
                schema: "Aquarium");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "Aquarium");
        }
    }
}
