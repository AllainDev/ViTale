using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHanoiKnowledgeSearchVector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Khoi phuc cot search_vector + index GIN da mat khi squash migrations (TASK-16).
            // Nguyen ban o migration 20260714035031_AddHanoiKnowledge (da bi xoa).
            // Can f_unaccent_immutable de lam ham IMMUTABLE (PG yeu cau cho generated column).

            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS unaccent;");

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION f_unaccent_immutable(text)
                RETURNS text
                LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT
                AS $$ SELECT public.unaccent('public.unaccent'::regdictionary, $1) $$;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE hanoi_knowledge
                ADD COLUMN search_vector tsvector
                GENERATED ALWAYS AS (
                    to_tsvector('simple',
                        f_unaccent_immutable(coalesce(question,'') || ' ' ||
                                 coalesce(answer,'') || ' ' ||
                                 coalesce(keywords,'')))
                ) STORED;
                """);

            migrationBuilder.Sql("""
                CREATE INDEX idx_hanoi_knowledge_search
                ON hanoi_knowledge USING GIN(search_vector);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_hanoi_knowledge_search;");
            migrationBuilder.Sql("ALTER TABLE hanoi_knowledge DROP COLUMN IF EXISTS search_vector;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS f_unaccent_immutable(text);");
        }
    }
}
