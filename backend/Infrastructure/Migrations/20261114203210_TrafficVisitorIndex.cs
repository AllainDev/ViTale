using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TrafficVisitorIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "idx_analytics_events_pageview_visitor",
                table: "analytics_events",
                columns: new[] { "visitor_id", "created_at" },
                filter: "name = 'page_view'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_analytics_events_pageview_visitor",
                table: "analytics_events");
        }
    }
}
