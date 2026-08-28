using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GefahrgutRechner.Migrations
{
    /// <inheritdoc />
    public partial class initialcreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DangerousGoods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UnNumber = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    HazardClass = table.Column<string>(type: "TEXT", nullable: true),
                    ClassificationCode = table.Column<string>(type: "TEXT", nullable: true),
                    PackingGroup = table.Column<string>(type: "TEXT", nullable: true),
                    TransportCategory = table.Column<int>(type: "INTEGER", nullable: true),
                    AdrLimit = table.Column<decimal>(type: "TEXT", nullable: true),
                    QuantityUnit = table.Column<string>(type: "TEXT", nullable: true),
                    CalculationFactor = table.Column<decimal>(type: "TEXT", nullable: true),
                    AdrVersion = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DangerousGoods", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DangerousGoods_Name",
                table: "DangerousGoods",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_DangerousGoods_UnNumber",
                table: "DangerousGoods",
                column: "UnNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DangerousGoods");
        }
    }
}
