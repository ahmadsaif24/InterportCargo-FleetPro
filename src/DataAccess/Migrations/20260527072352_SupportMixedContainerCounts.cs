using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterportCargo.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SupportMixedContainerCounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContainerType",
                table: "Quotations");

            migrationBuilder.AddColumn<int>(
                name: "TwentyFootCount",
                table: "Quotations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FortyFootCount",
                table: "Quotations",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TwentyFootCount",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "FortyFootCount",
                table: "Quotations");

            migrationBuilder.AddColumn<int>(
                name: "ContainerType",
                table: "Quotations",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
