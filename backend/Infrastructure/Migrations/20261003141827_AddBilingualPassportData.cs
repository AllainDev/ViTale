using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBilingualPassportData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "description_vi",
                table: "vouchers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_vi",
                table: "vouchers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_vi",
                table: "story_chapters",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "name_vi",
                table: "checkpoints",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "description_vi",
                table: "vouchers");

            migrationBuilder.DropColumn(
                name: "title_vi",
                table: "vouchers");

            migrationBuilder.DropColumn(
                name: "title_vi",
                table: "story_chapters");

            migrationBuilder.DropColumn(
                name: "name_vi",
                table: "checkpoints");
        }
    }
}
