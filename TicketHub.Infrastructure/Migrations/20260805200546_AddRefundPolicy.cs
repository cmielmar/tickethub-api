using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRefundPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "RefundAmount",
                table: "Orders",
                type: "numeric(10,2)",
                nullable: true);

            // EF scaffolds "" here, which is not a RefundPolicyKind — every pre-existing event
            // would fail to materialise on read. Events created before refunds existed were
            // refundable in full by implication, so that is what they get.
            migrationBuilder.AddColumn<string>(
                name: "RefundPolicy",
                table: "Events",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Full");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RefundAmount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RefundPolicy",
                table: "Events");
        }
    }
}
