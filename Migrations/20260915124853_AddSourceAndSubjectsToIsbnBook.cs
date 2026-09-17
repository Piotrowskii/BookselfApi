using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class AddSourceAndSubjectsToIsbnBook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "IsbnBooks",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Subjects",
                table: "IsbnBooks",
                type: "text[]",
                nullable: false,
                defaultValue: new List<string>());
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "IsbnBooks");

            migrationBuilder.DropColumn(
                name: "Subjects",
                table: "IsbnBooks");
        }
    }
}