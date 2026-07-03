using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameRules.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSectionType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Sections",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "list")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                table: "Sections");
        }
    }
}
