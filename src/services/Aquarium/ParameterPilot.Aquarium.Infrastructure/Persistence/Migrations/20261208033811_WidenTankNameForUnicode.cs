using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParameterPilot.Aquarium.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WidenTankNameForUnicode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "Aquarium",
                table: "Tanks",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Aquarium].[Tanks] WHERE DATALENGTH([Name]) > 200)
                    THROW 51000, 'Tank names exceed the original column width.', 1;
                """);
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "Aquarium",
                table: "Tanks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);
        }
    }
}
