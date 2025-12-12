using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjektZespolowy.SplitPayment.Migrations
{
    /// <inheritdoc />
    public partial class items_json : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ItemsJson",
                table: "SplitPaymentRequests",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ItemsJson",
                table: "SplitPaymentRequests");
        }
    }
}
