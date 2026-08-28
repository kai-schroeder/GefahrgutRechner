using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GefahrgutRechner.Migrations
{
    /// <inheritdoc />
    public partial class AdjustDangerousGoodForBam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdrLimit",
                table: "DangerousGoods");

            migrationBuilder.DropColumn(
                name: "QuantityUnit",
                table: "DangerousGoods");

            migrationBuilder.AddColumn<int>(
                name: "SequenceNumber",
                table: "DangerousGoods",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Specification",
                table: "DangerousGoods",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DangerousGoods_UnNumber_SequenceNumber",
                table: "DangerousGoods",
                columns: new[] { "UnNumber", "SequenceNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DangerousGoods_UnNumber_SequenceNumber",
                table: "DangerousGoods");

            migrationBuilder.DropColumn(
                name: "SequenceNumber",
                table: "DangerousGoods");

            migrationBuilder.DropColumn(
                name: "Specification",
                table: "DangerousGoods");

            migrationBuilder.AddColumn<decimal>(
                name: "AdrLimit",
                table: "DangerousGoods",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QuantityUnit",
                table: "DangerousGoods",
                type: "TEXT",
                nullable: true);
        }
    }
}
