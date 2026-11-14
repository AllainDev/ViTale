using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TrafficAnalytics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "visitor_id",
                table: "analytics_events",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "idx_analytics_events_name_created_visitor",
                table: "analytics_events",
                columns: new[] { "name", "created_at", "visitor_id" });

            // Backfill: cau hoi chat cu thanh chat_ask (tier chua biet) de bieu do khong bat dau tu 0.
            migrationBuilder.Sql(@"
INSERT INTO analytics_events (id, name, traveler_id, session_id, props, created_at)
SELECT gen_random_uuid(), 'chat_ask', s.traveler_id, 'backfill', '{""tier"":""unknown""}'::jsonb, m.created_at
FROM chat_messages m JOIN chat_sessions s ON s.id = m.session_id
WHERE m.role = 'User';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM analytics_events WHERE name = 'chat_ask' AND session_id = 'backfill';");

            migrationBuilder.DropIndex(
                name: "idx_analytics_events_name_created_visitor",
                table: "analytics_events");

            migrationBuilder.DropColumn(
                name: "visitor_id",
                table: "analytics_events");
        }
    }
}
