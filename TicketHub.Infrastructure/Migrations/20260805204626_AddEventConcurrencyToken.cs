using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEventConcurrencyToken : Migration
    {
        // Intentionally empty in both directions.
        //
        // EF scaffolds an AddColumn for "xmin" because it treats the concurrency token like any
        // other mapped property. It isn't one: xmin is a PostgreSQL system column present on
        // every table from the moment it's created, holding the id of the transaction that last
        // wrote the row. Running the generated DDL fails outright with
        //   ERROR: column name "xmin" conflicts with a system column name
        //
        // The mapping still has to exist so EF adds "AND xmin = @readVersion" to UPDATEs, but
        // that lives in the model snapshot, not in the schema. There is nothing to migrate.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
