using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterportCargo.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddPrepareQuotationModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GstAmount",
                table: "Quotations");

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountTotal",
                table: "Quotations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AdditionalChargesTotal",
                table: "Quotations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "QuotationRequestId",
                table: "Quotations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "QuotationAdditionalCharges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationAdditionalCharges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuotationAdditionalCharges_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuotationDiscounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationDiscounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuotationDiscounts_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_QuotationRequestId",
                table: "Quotations",
                column: "QuotationRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_QuotationAdditionalCharges_QuotationId",
                table: "QuotationAdditionalCharges",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_QuotationDiscounts_QuotationId",
                table: "QuotationDiscounts",
                column: "QuotationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Quotations_QuotationRequests_QuotationRequestId",
                table: "Quotations",
                column: "QuotationRequestId",
                principalTable: "QuotationRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Quotations_QuotationRequests_QuotationRequestId",
                table: "Quotations");

            migrationBuilder.DropTable(
                name: "QuotationAdditionalCharges");

            migrationBuilder.DropTable(
                name: "QuotationDiscounts");

            migrationBuilder.DropIndex(
                name: "IX_Quotations_QuotationRequestId",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "AdditionalChargesTotal",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "DiscountTotal",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "QuotationRequestId",
                table: "Quotations");

            migrationBuilder.AddColumn<decimal>(
                name: "GstAmount",
                table: "Quotations",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
