using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterportCargo.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddOptionalGst : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ApplyGst",
                table: "Quotations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "GstAmount",
                table: "Quotations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApplyGst",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "GstAmount",
                table: "Quotations");
        }
    }
}
