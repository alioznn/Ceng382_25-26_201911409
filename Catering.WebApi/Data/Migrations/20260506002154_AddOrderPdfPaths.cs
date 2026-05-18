using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catering.WebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderPdfPaths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AgreementPdfPath",
                table: "Orders",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptPdfPath",
                table: "Orders",
                type: "TEXT",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AgreementPdfPath",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ReceiptPdfPath",
                table: "Orders");
        }
    }
}
