using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Firmeza.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleReceiptFileName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReceiptFileName",
                table: "Sales",
                type: "character varying(260)",
                maxLength: 260,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceiptFileName",
                table: "Sales");
        }
    }
}
