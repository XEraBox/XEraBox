using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace XemuManager.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIsMissing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMissing",
                table: "Games",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsMissing",
                table: "Games");
        }
    }
}
