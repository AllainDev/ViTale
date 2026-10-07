using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnsureRefreshTokensTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS refresh_tokens (
                    id uuid NOT NULL,
                    traveler_id uuid NOT NULL,
                    token_hash character varying(64) NOT NULL,
                    created_at timestamp with time zone NOT NULL,
                    expires_at timestamp with time zone NOT NULL,
                    revoked_at timestamp with time zone,
                    replaced_by_token_id uuid,
                    created_by_ip text,
                    CONSTRAINT "PK_refresh_tokens" PRIMARY KEY (id),
                    CONSTRAINT "FK_refresh_tokens_travelers_traveler_id" FOREIGN KEY (traveler_id) REFERENCES travelers (id) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS idx_refresh_tokens_token_hash ON refresh_tokens (token_hash);
                CREATE INDEX IF NOT EXISTS idx_refresh_tokens_traveler_id ON refresh_tokens (traveler_id);
                CREATE INDEX IF NOT EXISTS idx_refresh_tokens_expires_at ON refresh_tokens (expires_at);
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS refresh_tokens;");
        }
    }
}
