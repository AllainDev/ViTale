using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// V-007: migration này lúc đầu commit với <c>Up()</c> rỗng (lỗi tooling) — Designer/snapshot vẫn
    /// đúng nhưng schema không tạo trên DB mới (testcontainer). Body được bổ sung sau, dùng
    /// <c>IF NOT EXISTS</c> để an toàn khi schema đã có sẵn ở <c>vitale_db</c> dev.
    /// </summary>
    public partial class QrBatchesEventsClaimFailures : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── doll_tokens — cột mới (FINDINGS V-007) ──
            migrationBuilder.Sql("""
                ALTER TABLE doll_tokens
                    ADD COLUMN IF NOT EXISTS batch_id uuid NULL,
                    ADD COLUMN IF NOT EXISTS batch_label text NULL,
                    ADD COLUMN IF NOT EXISTS note text NULL,
                    ADD COLUMN IF NOT EXISTS printed_at timestamp with time zone NULL,
                    ADD COLUMN IF NOT EXISTS exported_at timestamp with time zone NULL,
                    ADD COLUMN IF NOT EXISTS created_by_staff_id uuid NULL;
            """);
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS idx_doll_tokens_batch_id
                    ON doll_tokens (batch_id);
            """);

            // ── doll_token_batches ──
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS doll_token_batches (
                    id uuid PRIMARY KEY,
                    doll_id uuid NOT NULL,
                    label character varying(64) NOT NULL,
                    total_count integer NOT NULL DEFAULT 0,
                    note text NULL,
                    last_exported_at timestamp with time zone NULL,
                    last_printed_at timestamp with time zone NULL,
                    created_at timestamp with time zone NOT NULL,
                    created_by_staff_id uuid NULL,
                    CONSTRAINT fk_doll_token_batches_doll
                        FOREIGN KEY (doll_id) REFERENCES products(id) ON DELETE CASCADE
                );
            """);
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS idx_doll_token_batches_doll_id
                    ON doll_token_batches (doll_id);
                CREATE INDEX IF NOT EXISTS idx_doll_token_batches_created_at
                    ON doll_token_batches (created_at DESC);
                CREATE UNIQUE INDEX IF NOT EXISTS idx_doll_token_batches_doll_label
                    ON doll_token_batches (doll_id, label);
            """);

            // ── doll_token_events ──
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS doll_token_events (
                    id uuid PRIMARY KEY,
                    token_id uuid NOT NULL,
                    kind character varying(32) NOT NULL,
                    actor_staff_id uuid NULL,
                    actor_traveler_id uuid NULL,
                    note text NULL,
                    created_at timestamp with time zone NOT NULL,
                    CONSTRAINT fk_doll_token_events_token
                        FOREIGN KEY (token_id) REFERENCES doll_tokens(id) ON DELETE CASCADE
                );
            """);
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS idx_doll_token_events_token_id
                    ON doll_token_events (token_id);
                CREATE INDEX IF NOT EXISTS idx_doll_token_events_created_at
                    ON doll_token_events (created_at DESC);
                CREATE INDEX IF NOT EXISTS idx_doll_token_events_token_time
                    ON doll_token_events (token_id, created_at DESC);
            """);

            // ── claim_failures ──
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS claim_failures (
                    id uuid PRIMARY KEY,
                    ip_hash text NOT NULL,
                    reason_code text NOT NULL,
                    created_at timestamp with time zone NOT NULL
                );
            """);
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS idx_claim_failures_ip_hash
                    ON claim_failures (ip_hash);
                CREATE INDEX IF NOT EXISTS idx_claim_failures_created_at
                    ON claim_failures (created_at DESC);
                CREATE INDEX IF NOT EXISTS idx_claim_failures_ip_time
                    ON claim_failures (ip_hash, created_at DESC);
            """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không rollback cứng — body thêm vào sau, schema có thể do nguồn khác tạo.
        }
    }
}