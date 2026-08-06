using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class ChangeFavouriteToEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFavourite",
                table: "MemberBooks");

            migrationBuilder.AddColumn<int>(
                name: "FavouriteStatus",
                table: "MemberBooks",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FavouriteStatus",
                table: "MemberBooks");

            migrationBuilder.AddColumn<bool>(
                name: "IsFavourite",
                table: "MemberBooks",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
