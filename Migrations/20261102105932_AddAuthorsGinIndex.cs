using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookself.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthorsGinIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");

            migrationBuilder.Sql("""
                 CREATE OR REPLACE FUNCTION authors_search_text(text[])
                 RETURNS text
                 LANGUAGE sql
                 IMMUTABLE STRICT PARALLEL SAFE
                 AS $$ SELECT lower(array_to_string($1, ' | ')) $$;
                 """);
            
            // Delete index in case of failed build
            migrationBuilder.Sql("""
                 DO $$
                 BEGIN
                     IF EXISTS (
                         SELECT 1 FROM pg_index i
                         JOIN pg_class c ON c.oid = i.indexrelid
                         WHERE c.relname = 'IX_IsbnBooks_Authors_Trgm' AND NOT i.indisvalid
                     ) THEN
                         DROP INDEX "IX_IsbnBooks_Authors_Trgm";
                     END IF;
                 END $$;
                 """, suppressTransaction: true);

            migrationBuilder.Sql("""
                 CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_IsbnBooks_Authors_Trgm"
                 ON "IsbnBooks" USING gin (authors_search_text("Authors") gin_trgm_ops);
                 """, suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_IsbnBooks_Authors_Trgm";""", suppressTransaction: true);
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS authors_search_text(text[]);");
        }
    }
}
