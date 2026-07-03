using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameRules.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddGameSetupFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PlayerRules",
                table: "Games",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "QuickSetup",
                table: "Games",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlayerRules",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "QuickSetup",
                table: "Games");
        }
    }
}
