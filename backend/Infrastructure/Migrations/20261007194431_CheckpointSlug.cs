using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CheckpointSlug : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "slug",
                table: "checkpoints",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_checkpoints_slug",
                table: "checkpoints",
                column: "slug",
                unique: true,
                filter: "slug IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_checkpoints_slug",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "slug",
                table: "checkpoints");
        }
    }
}
