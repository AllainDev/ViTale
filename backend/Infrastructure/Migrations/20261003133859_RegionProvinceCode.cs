using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RegionProvinceCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "province_code",
                table: "regions",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE regions SET province_code = 'HN'  WHERE province_code IS NULL AND lower(name) IN ('hà nội','ha noi','hanoi','tp. hà nội');
                UPDATE regions SET province_code = 'HCM' WHERE province_code IS NULL AND lower(name) IN ('hồ chí minh','tp. hồ chí minh','ho chi minh','ho chi minh city','sài gòn','tp.hcm');
                UPDATE regions SET province_code = 'DN'  WHERE province_code IS NULL AND lower(name) IN ('đà nẵng','da nang','tp. đà nẵng');
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
