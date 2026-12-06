using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvestorVirtual.Data.Migrations
{
    /// <inheritdoc />
    public partial class MoveDaySimulationLogicToPortfolioEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DaySimulations");

            migrationBuilder.AddColumn<int>(
                name: "Day",
                table: "Portfolios",
                type: "int",
                nullable: false,
                defaultValue: 1,
                comment: "The simulation starts on day 1 and has a maximum of 10 days");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 1,
                column: "LogoPath",
                value: "~/images/logos/nvidia.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 2,
                column: "LogoPath",
                value: "~/images/logos/oracle.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 3,
                column: "LogoPath",
                value: "~/images/logos/lilly.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 4,
                column: "LogoPath",
                value: "~/images/logos/micron.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 5,
                column: "LogoPath",
                value: "~/images/logos/exxonmobil.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 6,
                column: "LogoPath",
                value: "~/images/logos/tesla.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 7,
                column: "LogoPath",
                value: "~/images/logos/rocketlab.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 8,
                column: "LogoPath",
                value: "~/images/logos/vertiv.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 9,
                column: "LogoPath",
                value: "~/images/logos/celsius.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 10,
                column: "LogoPath",
                value: "~/images/logos/vuaa.svg");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Day",
                table: "Portfolios");

            migrationBuilder.CreateTable(
                name: "DaySimulations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Day = table.Column<int>(type: "int", nullable: false, comment: "The simulation starts on day 1 and has a maximum of 10 days")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DaySimulations", x => x.Id);
                },
                comment: "This is a solo model used for the day simulation mechanic of the app");

            migrationBuilder.InsertData(
                table: "DaySimulations",
                columns: new[] { "Id", "Day" },
                values: new object[] { 1, 1 });

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 1,
                column: "LogoPath",
                value: "images/logos/nvidia.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 2,
                column: "LogoPath",
                value: "images/logos/oracle.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 3,
                column: "LogoPath",
                value: "images/logos/lilly.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 4,
                column: "LogoPath",
                value: "images/logos/micron.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 5,
                column: "LogoPath",
                value: "images/logos/exxonmobil.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 6,
                column: "LogoPath",
                value: "images/logos/tesla.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 7,
                column: "LogoPath",
                value: "images/logos/rocketlab.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 8,
                column: "LogoPath",
                value: "images/logos/vertiv.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 9,
                column: "LogoPath",
                value: "images/logos/celsius.svg");

            migrationBuilder.UpdateData(
                table: "Stocks",
                keyColumn: "Id",
                keyValue: 10,
                column: "LogoPath",
                value: "images/logos/vuaa.svg");
        }
    }
}