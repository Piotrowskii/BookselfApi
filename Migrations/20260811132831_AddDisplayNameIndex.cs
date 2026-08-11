using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class AddDisplayNameIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"CREATE INDEX ""IX_Members_DisplayName_Lower"" ON ""Members"" (lower(""DisplayName""));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Member_DisplayName",
                table: "Members");
        }
    }
}
