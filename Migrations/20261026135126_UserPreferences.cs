using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class UserPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LibraryVisibility",
                table: "MemberPreferences");

            migrationBuilder.AddColumn<int>(
                name: "PreferredLanguage",
                table: "MemberPreferences",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreferredLanguage",
                table: "MemberPreferences");

            migrationBuilder.AddColumn<int>(
                name: "LibraryVisibility",
                table: "MemberPreferences",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }
    }
}
