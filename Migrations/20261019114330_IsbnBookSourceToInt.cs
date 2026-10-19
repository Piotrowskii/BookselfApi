using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class IsbnBookSourceToInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 TRUNCATE "IsbnBooks";
                                 ALTER TABLE "IsbnBooks" ALTER COLUMN "Source" DROP DEFAULT;
                                 ALTER TABLE "IsbnBooks" ALTER COLUMN "Source" TYPE integer USING "Source"::integer;
                                 ALTER TABLE "IsbnBooks" ALTER COLUMN "Source" SET DEFAULT 0;
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 TRUNCATE "IsbnBooks";
                                 ALTER TABLE "IsbnBooks" ALTER COLUMN "Source" DROP DEFAULT;
                                 ALTER TABLE "IsbnBooks" ALTER COLUMN "Source" TYPE text USING "Source"::text;
                                 ALTER TABLE "IsbnBooks" ALTER COLUMN "Source" SET DEFAULT '';
                                 """);
        }
    }
}
