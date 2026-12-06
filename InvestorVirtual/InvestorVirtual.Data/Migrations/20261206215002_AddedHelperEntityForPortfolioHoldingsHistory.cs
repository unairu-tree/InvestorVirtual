using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvestorVirtual.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedHelperEntityForPortfolioHoldingsHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PortfolioHoldingsHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PortfolioGuid = table.Column<string>(type: "nvarchar(450)", nullable: false, comment: "The GUID of the portfolio to which this stock belongs."),
                    Day = table.Column<int>(type: "int", nullable: false, comment: "Maps the current ID entry to the current day"),
                    HoldingsValue = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false, comment: "Holds the final holding for that day. Will be accessed to be edited and to fuel the chart visualization")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioHoldingsHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioHoldingsHistories_Portfolios_PortfolioGuid",
                        column: x => x.PortfolioGuid,
                        principalTable: "Portfolios",
                        principalColumn: "Guid",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "This is a child/helper entity model that will link to each portfolio and hold their holdings history. Specifically made to cure the bane of not being able to display the portfolio chart properly");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioHoldingsHistories_PortfolioGuid",
                table: "PortfolioHoldingsHistories",
                column: "PortfolioGuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PortfolioHoldingsHistories");
        }
    }
}
