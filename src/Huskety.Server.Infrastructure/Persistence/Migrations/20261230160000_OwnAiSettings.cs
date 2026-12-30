using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261230160000_OwnAiSettings")]
    public partial class OwnAiSettingsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eigener KI-Zugang (US-602a), hoechstens einer je Konto. Der Schluessel nur mit Data Protection verschluesselt.
            migrationBuilder.CreateTable(
                name: "own_ai_settings",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    base_url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    protected_key = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_own_ai_settings", x => x.user_id);
                    table.ForeignKey(
                        name: "FK_own_ai_settings_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "own_ai_settings");
        }
    }
}
