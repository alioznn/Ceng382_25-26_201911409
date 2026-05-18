using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catering.WebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderCheckoutCartFieldsAndOrderConfirmed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CheckoutNotes",
                table: "Orders",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentCardLast4",
                table: "Orders",
                type: "TEXT",
                maxLength: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheckoutNotes",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PaymentCardLast4",
                table: "Orders");
        }
    }
}
