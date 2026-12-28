using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261228110000_NoteVersions")]
    public partial class NoteVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Wie ein Platzhalter (UnsetVersioned): nie gesetzt, Zeitpunkt = DateTimeOffset.MinValue. Der Abruf liefert das Feld
            // erst, wenn der Server die erste Fassung aufhebt.
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "note_version_count_changed_at",
                table: "tasks",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "'0001-01-01 00:00:00+00'");

            migrationBuilder.AddColumn<string>(
                name: "note_version_count_device",
                table: "tasks",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "note_version_count_value",
                table: "tasks",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "note_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "text", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    device = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    kept_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_note_versions", x => x.id);
                    table.ForeignKey(
                        name: "FK_note_versions_tasks_task_id",
                        column: x => x.task_id,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_note_versions_kept_at",
                table: "note_versions",
                column: "kept_at");

            migrationBuilder.CreateIndex(
                name: "IX_note_versions_task_id_kept_at",
                table: "note_versions",
                columns: new[] { "task_id", "kept_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "note_versions");

            migrationBuilder.DropColumn(name: "note_version_count_changed_at", table: "tasks");
            migrationBuilder.DropColumn(name: "note_version_count_device", table: "tasks");
            migrationBuilder.DropColumn(name: "note_version_count_value", table: "tasks");
        }
    }
}
