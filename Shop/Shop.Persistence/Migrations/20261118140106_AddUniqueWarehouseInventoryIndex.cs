using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueWarehouseInventoryIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WarehouseInventories_WarehouseId",
                table: "WarehouseInventories");

            migrationBuilder.CreateIndex(
                name: "UX_WarehouseInventories_Warehouse_Product_Variant",
                table: "WarehouseInventories",
                columns: new[] { "WarehouseId", "ProductId", "ProductVariantId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_WarehouseInventories_Warehouse_Product_Variant",
                table: "WarehouseInventories");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseInventories_WarehouseId",
                table: "WarehouseInventories",
                column: "WarehouseId");
        }
    }
}
