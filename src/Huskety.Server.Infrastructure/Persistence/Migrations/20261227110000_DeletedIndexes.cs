using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261227110000_DeletedIndexes")]
    public partial class DeletedIndexes : Migration
    {
        private static readonly string[] _tables = ["folders", "lists", "tasks"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Teilindex nur ueber den Papierkorb: Die taegliche Pflege sucht abgelaufene Eintraege, ohne die Tabellen zu durchsuchen.
            // Ein Index auf dem Teil einer Complex Property laesst sich im Modell nicht ausdruecken, daher hier als SQL.
            foreach (var table in _tables)
            {
                migrationBuilder.Sql(
                    $"CREATE INDEX \"IX_{table}_deleted_changed_at\" ON {table} (deleted_changed_at) WHERE deleted_value");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in _tables)
            {
                migrationBuilder.Sql($"DROP INDEX \"IX_{table}_deleted_changed_at\"");
            }
        }
    }
}
