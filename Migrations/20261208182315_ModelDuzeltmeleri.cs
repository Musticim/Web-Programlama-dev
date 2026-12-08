using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class ModelDuzeltmeleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VeterinerMusaitlikler_VeterinerId",
                table: "VeterinerMusaitlikler");

            migrationBuilder.DropIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_McpApiAnahtari",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<double>(
                name: "Ucret",
                table: "Randevular",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.AlterColumn<double>(
                name: "Ucret",
                table: "Hizmetler",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerMusaitlikler_VeterinerId_Gun_BaslangicSaati",
                table: "VeterinerMusaitlikler",
                columns: new[] { "VeterinerId", "Gun", "BaslangicSaati" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_McpApiAnahtari",
                table: "AspNetUsers",
                column: "McpApiAnahtari",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VeterinerMusaitlikler_VeterinerId_Gun_BaslangicSaati",
                table: "VeterinerMusaitlikler");

            migrationBuilder.DropIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_McpApiAnahtari",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<decimal>(
                name: "Ucret",
                table: "Randevular",
                type: "TEXT",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<decimal>(
                name: "Ucret",
                table: "Hizmetler",
                type: "TEXT",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerMusaitlikler_VeterinerId",
                table: "VeterinerMusaitlikler",
                column: "VeterinerId");

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_McpApiAnahtari",
                table: "AspNetUsers",
                column: "McpApiAnahtari");
        }
    }
}
