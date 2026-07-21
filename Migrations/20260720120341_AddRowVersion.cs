using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Internal;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class AddRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SyncInfos");

            migrationBuilder.CreateSequence(
                name: "GlobalRowVersionSeq");

            migrationBuilder.AddColumn<long>(
                name: "RowVersion",
                table: "Shelves",
                type: "bigint",
                rowVersion: true,
                nullable: false,
                defaultValueSql: "nextval('\"GlobalRowVersionSeq\"')");

            migrationBuilder.AddColumn<long>(
                name: "RowVersion",
                table: "ShelfBooks",
                type: "bigint",
                rowVersion: true,
                nullable: false,
                defaultValueSql: "nextval('\"GlobalRowVersionSeq\"')");

            migrationBuilder.AddColumn<long>(
                name: "RowVersion",
                table: "MemberBooks",
                type: "bigint",
                rowVersion: true,
                nullable: false,
                defaultValueSql: "nextval('\"GlobalRowVersionSeq\"')");

            migrationBuilder.AddColumn<long>(
                name: "RowVersion",
                table: "Bookshelves",
                type: "bigint",
                rowVersion: true,
                nullable: false,
                defaultValueSql: "nextval('\"GlobalRowVersionSeq\"')");

            migrationBuilder.Sql(@"
                CREATE OR REPLACE FUNCTION update_row_version()
                RETURNS TRIGGER AS $$
                BEGIN
                    NEW.""RowVersion"" = nextval('""GlobalRowVersionSeq""');
                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;
            ");

            var syncTables = new[] { "Bookshelves", "MemberBooks", "Shelves", "ShelfBooks" };

            foreach (var table in syncTables)
            {
                migrationBuilder.Sql($@"
                    CREATE TRIGGER trg_{table}_update_row_version
                    BEFORE UPDATE ON ""{table}""
                    FOR EACH ROW
                    EXECUTE FUNCTION update_row_version();
                ");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var syncTables = new[] { "Bookshelves", "MemberBooks", "Shelves", "ShelfBooks" };

            foreach (var table in syncTables)
            {
                migrationBuilder.Sql($"DROP TRIGGER IF EXISTS trg_{table}_update_row_version ON \"{table}\";");
            }
            
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS update_row_version;");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Shelves");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "ShelfBooks");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "MemberBooks");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Bookshelves");

            migrationBuilder.DropSequence(
                name: "GlobalRowVersionSeq");

            migrationBuilder.CreateTable(
                name: "SyncInfos",
                columns: table => new
                {
                    MemberId = table.Column<string>(type: "text", nullable: false),
                    LastSyncDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SyncToken = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncInfos", x => x.MemberId);
                    table.ForeignKey(
                        name: "FK_SyncInfos_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }
    }
}
