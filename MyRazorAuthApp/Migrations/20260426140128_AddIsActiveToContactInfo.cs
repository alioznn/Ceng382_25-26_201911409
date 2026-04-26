using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyRazorAuthApp.Migrations
{
    /// <inheritdoc />
    public partial class AddIsActiveToContactInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "ContactInfos",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "ContactInfos");
        }
    }
}
