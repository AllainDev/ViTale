using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StaffAccountsAndRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "display_name",
                table: "admin_users",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "admin_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "failed_login_count",
                table: "admin_users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "admin_users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_login_at",
                table: "admin_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "lockout_until",
                table: "admin_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "must_change_password",
                table: "admin_users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "password_changed_at",
                table: "admin_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "role",
                table: "admin_users",
                type: "text",
                nullable: false,
                defaultValue: "Admin");

            migrationBuilder.AddColumn<DateTime>(
                name: "totp_enabled_at",
                table: "admin_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "totp_last_step",
                table: "admin_users",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "totp_secret_enc",
                table: "admin_users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "admin_users",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.CreateTable(
                name: "staff_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: true),
                    staff_username = table.Column<string>(type: "text", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    entity_type = table.Column<string>(type: "text", nullable: true),
                    entity_id = table.Column<string>(type: "text", nullable: true),
                    summary = table.Column<string>(type: "text", nullable: true),
                    success = table.Column<bool>(type: "boolean", nullable: false),
                    ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_staff_audit_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "staff_recovery_codes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    used_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_staff_recovery_codes", x => x.id);
                    table.ForeignKey(
                        name: "FK_staff_recovery_codes_admin_users_staff_id",
                        column: x => x.staff_id,
                        principalTable: "admin_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "staff_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoke_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_staff_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_staff_sessions_admin_users_staff_id",
                        column: x => x.staff_id,
                        principalTable: "admin_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_admin_users_email",
                table: "admin_users",
                column: "email",
                unique: true,
                filter: "email IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_admin_users_role",
                table: "admin_users",
                sql: "role in ('Admin','Manager')");

            migrationBuilder.CreateIndex(
                name: "idx_staff_audit_logs_action",
                table: "staff_audit_logs",
                column: "action");

            migrationBuilder.CreateIndex(
                name: "idx_staff_audit_logs_created_at",
                table: "staff_audit_logs",
                column: "created_at",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "idx_staff_audit_logs_staff_id",
                table: "staff_audit_logs",
                column: "staff_id");

            migrationBuilder.CreateIndex(
                name: "IX_staff_recovery_codes_staff_id",
                table: "staff_recovery_codes",
                column: "staff_id");

            migrationBuilder.CreateIndex(
                name: "idx_staff_sessions_expires_at",
                table: "staff_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "idx_staff_sessions_staff_id",
                table: "staff_sessions",
                column: "staff_id");

            migrationBuilder.CreateIndex(
                name: "idx_staff_sessions_token_hash",
                table: "staff_sessions",
                column: "token_hash",
                unique: true);

            // V03: dữ liệu cũ — mọi tài khoản cũ bị đánh dấu phải đổi mật khẩu + role Admin.
            migrationBuilder.Sql("UPDATE admin_users SET display_name = username WHERE display_name = '' OR display_name IS NULL;");
            migrationBuilder.Sql("UPDATE admin_users SET must_change_password = TRUE, role = 'Admin';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "staff_audit_logs");

            migrationBuilder.DropTable(
                name: "staff_recovery_codes");

            migrationBuilder.DropTable(
                name: "staff_sessions");

            migrationBuilder.DropIndex(
                name: "idx_admin_users_email",
                table: "admin_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_admin_users_role",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "display_name",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "email",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "failed_login_count",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "last_login_at",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "lockout_until",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "must_change_password",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "password_changed_at",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "role",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "totp_enabled_at",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "totp_last_step",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "totp_secret_enc",
                table: "admin_users");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "admin_users");
        }
    }
}
