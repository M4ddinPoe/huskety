using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Huskety.Server.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HusketyDbContext))]
    [Migration("20261228140000_ChangeNotifications")]
    public partial class ChangeNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Live-Aktualisierung (US-408): Jede Erhoehung des Aenderungszaehlers meldet "Konto-ID:Nummer" auf dem Kanal
            // huskety_changes. PostgreSQL stellt die Meldung erst beim Abschluss der Transaktion zu, bei einem Rollback nie.
            // Nur IDs und Nummern, keine Inhalte. Ein Trigger ist im Modell nicht ausdrueckbar, daher hier als SQL.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION huskety_notify_changes() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    PERFORM pg_notify('huskety_changes', NEW."Id"::text || ':' || NEW."ChangeCounter"::text);
                    RETURN NULL;
                END
                $$;
                """);
            migrationBuilder.Sql(
                """
                CREATE TRIGGER users_change_counter_notify
                AFTER UPDATE OF "ChangeCounter" ON users
                FOR EACH ROW WHEN (NEW."ChangeCounter" IS DISTINCT FROM OLD."ChangeCounter")
                EXECUTE FUNCTION huskety_notify_changes();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER users_change_counter_notify ON users");
            migrationBuilder.Sql("DROP FUNCTION huskety_notify_changes()");
        }
    }
}
