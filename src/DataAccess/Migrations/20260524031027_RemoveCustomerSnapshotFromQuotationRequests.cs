using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterportCargo.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCustomerSnapshotFromQuotationRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompanyName",
                table: "QuotationRequests");

            migrationBuilder.DropColumn(
                name: "CustomerEmail",
                table: "QuotationRequests");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "QuotationRequests");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                table: "QuotationRequests");

            migrationBuilder.CreateIndex(
                name: "IX_QuotationRequests_CustomerId",
                table: "QuotationRequests",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_QuotationRequests_Customers_CustomerId",
                table: "QuotationRequests",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QuotationRequests_Customers_CustomerId",
                table: "QuotationRequests");

            migrationBuilder.DropIndex(
                name: "IX_QuotationRequests_CustomerId",
                table: "QuotationRequests");

            migrationBuilder.AddColumn<string>(
                name: "CompanyName",
                table: "QuotationRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerEmail",
                table: "QuotationRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "QuotationRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                table: "QuotationRequests",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
