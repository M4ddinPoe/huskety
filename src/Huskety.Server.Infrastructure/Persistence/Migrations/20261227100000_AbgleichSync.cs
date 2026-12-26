using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261227100000_AbgleichSync")]
    public partial class AbgleichSync : Migration
    {
        private const string _allRows = """
            SELECT 'folders' AS t, id, owner_id, created_at FROM folders
            UNION ALL SELECT 'lists', id, owner_id, created_at FROM lists
            UNION ALL SELECT 'tasks', id, owner_id, created_at FROM tasks
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ChangeCounter", table: "users", type: "bigint", nullable: false, defaultValue: 0L);
            migrationBuilder.AddColumn<long>(
                name: "PrunedUpTo", table: "users", type: "bigint", nullable: false, defaultValue: 0L);

            foreach (var table in new[] { "folders", "lists", "tasks" })
            {
                migrationBuilder.AddColumn<long>(
                    name: "change_number", table: table, type: "bigint", nullable: false, defaultValue: 0L);
                migrationBuilder.CreateIndex(
                    name: $"IX_{table}_owner_id_change_number", table: table, columns: new[] { "owner_id", "change_number" });
            }

            // Wie ein Platzhalter (UnsetVersioned): nie gesetzt, Zeitpunkt = DateTimeOffset.MinValue. So wird ein sortMode-Push
            // fuer Bestandslisten genauso behandelt wie fuer neue Eintraege.
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "sort_mode_changed_at", table: "lists", type: "timestamp with time zone", nullable: false,
                defaultValueSql: "'0001-01-01 00:00:00+00'");
            migrationBuilder.AddColumn<string>(
                name: "sort_mode_device", table: "lists", type: "character varying(64)", maxLength: 64, nullable: false,
                defaultValue: "");
            migrationBuilder.AddColumn<string>(
                name: "sort_mode_value", table: "lists", type: "character varying(50)", maxLength: 50, nullable: false,
                defaultValue: "manual");

            CreateTables(migrationBuilder);
            NumberExistingRows(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "applied_changes");
            migrationBuilder.DropTable(name: "tombstones");

            foreach (var table in new[] { "folders", "lists", "tasks" })
            {
                migrationBuilder.DropIndex(name: $"IX_{table}_owner_id_change_number", table: table);
                migrationBuilder.DropColumn(name: "change_number", table: table);
            }

            migrationBuilder.DropColumn(name: "sort_mode_changed_at", table: "lists");
            migrationBuilder.DropColumn(name: "sort_mode_device", table: "lists");
            migrationBuilder.DropColumn(name: "sort_mode_value", table: "lists");
            migrationBuilder.DropColumn(name: "ChangeCounter", table: "users");
            migrationBuilder.DropColumn(name: "PrunedUpTo", table: "users");
        }

        private static void CreateTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "applied_changes",
                columns: table => new
                {
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    change_id = table.Column<Guid>(type: "uuid", nullable: false),
                    applied_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_applied_changes", x => new { x.owner_id, x.change_id });
                    table.ForeignKey(
                        name: "FK_applied_changes_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tombstones",
                columns: table => new
                {
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    change_number = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tombstones", x => new { x.owner_id, x.id });
                    table.ForeignKey(
                        name: "FK_tombstones_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_applied_changes_applied_at", table: "applied_changes", column: "applied_at");
            migrationBuilder.CreateIndex(
                name: "IX_tombstones_owner_id_change_number", table: "tombstones", columns: new[] { "owner_id", "change_number" });
            migrationBuilder.CreateIndex(
                name: "IX_tombstones_removed_at", table: "tombstones", column: "removed_at");
        }

        /// <summary>Bestehende Eintraege bekommen je Konto fortlaufende Nummern, damit der erste Abruf ab 0 sie alle liefert.</summary>
        private static void NumberExistingRows(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "folders", "lists", "tasks" })
            {
                migrationBuilder.Sql($"""
                    WITH all_rows AS ({_allRows}),
                    numbered AS (
                        SELECT t, id, row_number() OVER (PARTITION BY owner_id ORDER BY created_at, id) AS n FROM all_rows
                    )
                    UPDATE {table} AS target SET change_number = numbered.n
                    FROM numbered WHERE numbered.t = '{table}' AND numbered.id = target.id;
                    """);
            }

            migrationBuilder.Sql($"""
                UPDATE users AS u SET "ChangeCounter" = counted.total
                FROM (SELECT owner_id, count(*) AS total FROM ({_allRows}) AS all_rows GROUP BY owner_id) AS counted
                WHERE counted.owner_id = u."Id";
                """);
        }
    }
}
