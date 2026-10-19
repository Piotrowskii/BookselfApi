using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class MemberAchievementTypeToInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 TRUNCATE "MemberAchievements";
                                 ALTER TABLE "MemberAchievements" ALTER COLUMN "Type" DROP DEFAULT;
                                 ALTER TABLE "MemberAchievements" ALTER COLUMN "Type" TYPE integer USING "Type"::integer;
                                 ALTER TABLE "MemberAchievements" ALTER COLUMN "Type" SET DEFAULT 0;
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 TRUNCATE "MemberAchievements";
                                 ALTER TABLE "MemberAchievements" ALTER COLUMN "Type" DROP DEFAULT;
                                 ALTER TABLE "MemberAchievements" ALTER COLUMN "Type" TYPE text USING "Type"::text;
                                 ALTER TABLE "MemberAchievements" ALTER COLUMN "Type" SET DEFAULT '';
                                 """);
        }
    }
}
