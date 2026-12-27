using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261226091848_TodoTables")]
    public partial class TodoTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "folders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    deleted_value = table.Column<bool>(type: "boolean", nullable: false),
                    name_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    name_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name_value = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sort_order_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sort_order_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    sort_order_value = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_folders", x => x.id);
                    table.ForeignKey(
                        name: "FK_folders_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lists",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    color_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    color_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    color_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    deleted_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    deleted_value = table.Column<bool>(type: "boolean", nullable: false),
                    folder_id_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    folder_id_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    folder_id_value = table.Column<Guid>(type: "uuid", nullable: true),
                    icon_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    icon_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    icon_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    name_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    name_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name_value = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sort_order_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sort_order_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    sort_order_value = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lists", x => x.id);
                    table.ForeignKey(
                        name: "FK_lists_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    completed_value = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    deleted_value = table.Column<bool>(type: "boolean", nullable: false),
                    due_date_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    due_date_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    due_date_value = table.Column<DateOnly>(type: "date", nullable: true),
                    due_time_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    due_time_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    due_time_value = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    list_id_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    list_id_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    list_id_value = table.Column<Guid>(type: "uuid", nullable: true),
                    note_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    note_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    note_value = table.Column<string>(type: "text", nullable: true),
                    reminder_at_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reminder_at_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reminder_at_value = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    sort_order_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sort_order_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    sort_order_value = table.Column<long>(type: "bigint", nullable: false),
                    title_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    title_device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    title_value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tasks", x => x.id);
                    table.ForeignKey(
                        name: "FK_tasks_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_folders_owner_id_id",
                table: "folders",
                columns: new[] { "owner_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_lists_owner_id_id",
                table: "lists",
                columns: new[] { "owner_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_tasks_owner_id_id",
                table: "tasks",
                columns: new[] { "owner_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "folders");

            migrationBuilder.DropTable(
                name: "lists");

            migrationBuilder.DropTable(
                name: "tasks");
        }
    }
}
