using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParameterPilot.Aquarium.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddParameterDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParameterDefinitions",
                schema: "Aquarium",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParameterDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ParameterDefinitionRevisions",
                schema: "Aquarium",
                columns: table => new
                {
                    DefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    RulesJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParameterDefinitionRevisions", x => new { x.DefinitionId, x.Revision });
                    table.ForeignKey(
                        name: "FK_ParameterDefinitionRevisions_ParameterDefinitions_DefinitionId",
                        column: x => x.DefinitionId,
                        principalSchema: "Aquarium",
                        principalTable: "ParameterDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TankParameterSelections",
                schema: "Aquarium",
                columns: table => new
                {
                    TankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParameterDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelectedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TankParameterSelections", x => new { x.TankId, x.ParameterDefinitionId });
                    table.ForeignKey(
                        name: "FK_TankParameterSelections_ParameterDefinitions_ParameterDefinitionId",
                        column: x => x.ParameterDefinitionId,
                        principalSchema: "Aquarium",
                        principalTable: "ParameterDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TankParameterSelections_Tanks_TankId",
                        column: x => x.TankId,
                        principalSchema: "Aquarium",
                        principalTable: "Tanks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TankParameterSelections_ParameterDefinitionId",
                schema: "Aquarium",
                table: "TankParameterSelections",
                column: "ParameterDefinitionId");

            // SPEC-03 approved built-in definitions, revision 1. Keep this migration immutable.
            // Source: docs/api/schemas/stage-2-seed-proposal.json.
            (Guid Id, string RulesJson)[] definitions =
            [
                (new Guid("b1ba0000-0000-4000-8000-000000000001"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000001","definitionRevision":1,"family":"pH","displayName":"pH","quantity":"hydrogen-ion activity index","reportingBasis":"pH scale as reported by the test method","allowedUnits":[{"unitCode":"pH","displayLabel":"pH","maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000002"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000002","definitionRevision":1,"family":"ammonia","displayName":"Total ammonia nitrogen (TAN)","quantity":"mass concentration","reportingBasis":"total NH3 + NH4+, expressed as nitrogen","allowedUnits":[{"unitCode":"mg/L-as-N","displayLabel":"mg/L as N","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000003"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000003","definitionRevision":1,"family":"ammonia","displayName":"Free ammonia (NH3)","quantity":"mass concentration","reportingBasis":"un-ionised NH3, expressed as NH3","allowedUnits":[{"unitCode":"mg/L-as-NH3","displayLabel":"mg/L as NH3","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000004"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000004","definitionRevision":1,"family":"nitrite","displayName":"Nitrite as NO2","quantity":"mass concentration","reportingBasis":"nitrite, expressed as NO2","allowedUnits":[{"unitCode":"mg/L-as-NO2","displayLabel":"mg/L as NO2","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000005"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000005","definitionRevision":1,"family":"nitrite","displayName":"Nitrite as N","quantity":"mass concentration","reportingBasis":"nitrite nitrogen, expressed as N","allowedUnits":[{"unitCode":"mg/L-as-N","displayLabel":"mg/L as N","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000006"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000006","definitionRevision":1,"family":"nitrate","displayName":"Nitrate as NO3","quantity":"mass concentration","reportingBasis":"nitrate, expressed as NO3","allowedUnits":[{"unitCode":"mg/L-as-NO3","displayLabel":"mg/L as NO3","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000007"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000007","definitionRevision":1,"family":"nitrate","displayName":"Nitrate as N","quantity":"mass concentration","reportingBasis":"nitrate nitrogen, expressed as N","allowedUnits":[{"unitCode":"mg/L-as-N","displayLabel":"mg/L as N","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000008"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000008","definitionRevision":1,"family":"phosphate","displayName":"Orthophosphate as PO4","quantity":"mass concentration","reportingBasis":"orthophosphate, expressed as PO4; not total phosphorus","allowedUnits":[{"unitCode":"mg/L-as-PO4","displayLabel":"mg/L as PO4","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000009"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000009","definitionRevision":1,"family":"phosphate","displayName":"Orthophosphate as P","quantity":"mass concentration","reportingBasis":"orthophosphate phosphorus, expressed as P; not total phosphorus","allowedUnits":[{"unitCode":"mg/L-as-P","displayLabel":"mg/L as P","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000010"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000010","definitionRevision":1,"family":"calcium","displayName":"Calcium","quantity":"mass concentration","reportingBasis":"calcium, expressed as Ca","allowedUnits":[{"unitCode":"mg/L-as-Ca","displayLabel":"mg/L as Ca","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000011"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000011","definitionRevision":1,"family":"magnesium","displayName":"Magnesium","quantity":"mass concentration","reportingBasis":"magnesium, expressed as Mg","allowedUnits":[{"unitCode":"mg/L-as-Mg","displayLabel":"mg/L as Mg","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
                (new Guid("b1ba0000-0000-4000-8000-000000000012"), """{"parameterDefinitionId":"b1ba0000-0000-4000-8000-000000000012","definitionRevision":1,"family":"alkalinity","displayName":"Total alkalinity","quantity":"acid-neutralising capacity","reportingBasis":"total alkalinity, expressed as CaCO3 equivalent","allowedUnits":[{"unitCode":"mg/L-as-CaCO3","displayLabel":"mg/L as CaCO3","minimum":0,"maximum":1000000,"decimalPlaces":6}],"qualifiers":["exact","belowDetectionLimit","aboveDetectionLimit"]}"""),
            ];
            foreach (var (id, rulesJson) in definitions)
            {
                migrationBuilder.InsertData("ParameterDefinitions", ["Id", "IsActive"], [id, true], "Aquarium");
                migrationBuilder.InsertData("ParameterDefinitionRevisions", ["DefinitionId", "Revision", "RulesJson"],
                    [id, 1, rulesJson], "Aquarium");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParameterDefinitionRevisions",
                schema: "Aquarium");

            migrationBuilder.DropTable(
                name: "TankParameterSelections",
                schema: "Aquarium");

            migrationBuilder.DropTable(
                name: "ParameterDefinitions",
                schema: "Aquarium");
        }
    }
}
