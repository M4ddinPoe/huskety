using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261228230000_NtfySettings")]
    public partial class NtfySettingsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ntfy-Anbindung (US-503a), hoechstens eine je Konto. Das Token nur mit Data Protection verschluesselt.
            migrationBuilder.CreateTable(
                name: "ntfy_settings",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    server_url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    topic = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    protected_token = table.Column<string>(type: "text", nullable: true),
                    hide_title = table.Column<bool>(type: "boolean", nullable: false),
                    last_error = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ntfy_settings", x => x.user_id);
                    table.ForeignKey(
                        name: "FK_ntfy_settings_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ntfy_settings");
        }
    }
}
