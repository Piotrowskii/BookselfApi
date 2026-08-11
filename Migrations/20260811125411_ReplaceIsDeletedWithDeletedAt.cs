using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceIsDeletedWithDeletedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Shelves");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "ShelfBooks");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "MemberBooks");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Bookshelves");

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Shelves",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "ShelfBooks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "MemberBooks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Bookshelves",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Shelves");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "ShelfBooks");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "MemberBooks");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Bookshelves");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Shelves",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "ShelfBooks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "MemberBooks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Bookshelves",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
