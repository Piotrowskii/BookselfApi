using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class SingleSourceIsbnBooks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MemberBooks_IsbnBooks_IsbnBookId",
                table: "MemberBooks");

            migrationBuilder.DropTable(
                name: "BookCovers");

            migrationBuilder.DropIndex(
                name: "IX_MemberBooks_IsbnBookId",
                table: "MemberBooks");

            migrationBuilder.DropIndex(
                name: "IX_IsbnBooks_Isbn",
                table: "IsbnBooks");

            migrationBuilder.DropColumn(
                name: "IsbnBookId",
                table: "MemberBooks");

            migrationBuilder.DropColumn(
                name: "CoverLastCheckedAt",
                table: "IsbnBooks");

            migrationBuilder.DropColumn(
                name: "Sources",
                table: "IsbnBooks");

            migrationBuilder.AddColumn<string>(
                name: "CoverUrl",
                table: "IsbnBooks",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "IsbnBooks",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_IsbnBooks_Isbn_Source",
                table: "IsbnBooks",
                columns: new[] { "Isbn", "Source" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IsbnBooks_Isbn_Source",
                table: "IsbnBooks");

            migrationBuilder.DropColumn(
                name: "CoverUrl",
                table: "IsbnBooks");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "IsbnBooks");

            migrationBuilder.AddColumn<Guid>(
                name: "IsbnBookId",
                table: "MemberBooks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CoverLastCheckedAt",
                table: "IsbnBooks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "Sources",
                table: "IsbnBooks",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.CreateTable(
                name: "BookCovers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IsbnBookId = table.Column<Guid>(type: "uuid", nullable: false),
                    Isbn = table.Column<string>(type: "text", nullable: false),
                    Source = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookCovers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookCovers_IsbnBooks_IsbnBookId",
                        column: x => x.IsbnBookId,
                        principalTable: "IsbnBooks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberBooks_IsbnBookId",
                table: "MemberBooks",
                column: "IsbnBookId");

            migrationBuilder.CreateIndex(
                name: "IX_IsbnBooks_Isbn",
                table: "IsbnBooks",
                column: "Isbn");

            migrationBuilder.CreateIndex(
                name: "IX_BookCovers_IsbnBookId",
                table: "BookCovers",
                column: "IsbnBookId");

            migrationBuilder.AddForeignKey(
                name: "FK_MemberBooks_IsbnBooks_IsbnBookId",
                table: "MemberBooks",
                column: "IsbnBookId",
                principalTable: "IsbnBooks",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
