using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class ChangeMemberBookToShelfBookRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShelfBooks_MemberBookId",
                table: "ShelfBooks");

            migrationBuilder.DropColumn(
                name: "ShelfBookId",
                table: "MemberBooks");

            migrationBuilder.CreateIndex(
                name: "IX_ShelfBooks_MemberBookId",
                table: "ShelfBooks",
                column: "MemberBookId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShelfBooks_MemberBookId",
                table: "ShelfBooks");

            migrationBuilder.AddColumn<Guid>(
                name: "ShelfBookId",
                table: "MemberBooks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShelfBooks_MemberBookId",
                table: "ShelfBooks",
                column: "MemberBookId",
                unique: true);
        }
    }
}
