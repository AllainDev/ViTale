using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddChatQuotaAndSubscription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Plan 1 / Final review Critical #2: includes FK with travelers ON DELETE CASCADE
            // so chat_quota_usage + premium_subscriptions rows are removed with their traveler.
            // Uses raw SQL for CreateTable (with FK inline) since EF's default scaffolding
            // emits FK as separate AddForeignKey; combined version is atomic.

            migrationBuilder.Sql(@"
                CREATE TABLE chat_quota_usage (
                    traveler_id UUID NOT NULL,
                    daily_count INTEGER NOT NULL,
                    window_started_at TIMESTAMPTZ NULL,
                    updated_at TIMESTAMPTZ NOT NULL,
                    CONSTRAINT PK_chat_quota_usage PRIMARY KEY (traveler_id),
                    CONSTRAINT FK_chat_quota_usage_travelers_traveler_id
                        FOREIGN KEY (traveler_id) REFERENCES travelers(id) ON DELETE CASCADE
                );
            ");

            migrationBuilder.Sql(@"
                CREATE TABLE premium_subscriptions (
                    id UUID NOT NULL,
                    traveler_id UUID NOT NULL,
                    plan TEXT NOT NULL,
                    status TEXT NOT NULL,
                    started_at TIMESTAMPTZ NOT NULL,
                    expires_at TIMESTAMPTZ NOT NULL,
                    cancelled_at TIMESTAMPTZ NULL,
                    payment_provider_txn_id TEXT NULL,
                    created_by_admin BOOLEAN NOT NULL,
                    created_at TIMESTAMPTZ NOT NULL,
                    CONSTRAINT PK_premium_subscriptions PRIMARY KEY (id),
                    CONSTRAINT FK_premium_subscriptions_travelers_traveler_id
                        FOREIGN KEY (traveler_id) REFERENCES travelers(id) ON DELETE CASCADE
                );
            ");

            migrationBuilder.Sql("CREATE INDEX idx_premium_subs_traveler ON premium_subscriptions (traveler_id);");
            migrationBuilder.Sql("CREATE INDEX idx_premium_subs_status_expires ON premium_subscriptions (status, expires_at);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS premium_subscriptions;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS chat_quota_usage;");
        }
    }
}