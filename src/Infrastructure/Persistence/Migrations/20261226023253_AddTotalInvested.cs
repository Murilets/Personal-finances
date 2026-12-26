using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinChat.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTotalInvested : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TotalInvested",
                table: "BankConnections",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TotalInvested",
                table: "BankConnections");
        }
    }
}
