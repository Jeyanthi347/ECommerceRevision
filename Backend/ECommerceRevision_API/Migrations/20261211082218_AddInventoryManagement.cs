
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerceRevision_API.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create the Inventory table.
            migrationBuilder.CreateTable(
                name: "Inventories",
                columns: table => new
                {
                    InventoryId = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),

                    ProductId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    AvailableStock = table.Column<int>(
                        type: "int",
                        nullable: false,
                        defaultValue: 0),

                    ReorderLevel = table.Column<int>(
                        type: "int",
                        nullable: false,
                        defaultValue: 5),

                    LastUpdated = table.Column<DateTime>(
                        type: "datetime2",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_Inventories",
                        x => x.InventoryId);

                    table.CheckConstraint(
                        "CK_Inventories_AvailableStock",
                        "[AvailableStock] >= 0");

                    table.CheckConstraint(
                        "CK_Inventories_ReorderLevel",
                        "[ReorderLevel] >= 0");

                    table.ForeignKey(
                        name: "FK_Inventories_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Cascade);
                });

            // Ensure each product has only one Inventory record.
            migrationBuilder.CreateIndex(
                name: "IX_Inventories_ProductId",
                table: "Inventories",
                column: "ProductId",
                unique: true);

            // Copy existing product stock into the Inventory table.
            // This preserves stock for products already in the database.
            migrationBuilder.Sql(
                """
                INSERT INTO Inventories
                    (ProductId, AvailableStock, ReorderLevel, LastUpdated)
                SELECT
                    ProductId,
                    StockQuantity,
                    5,
                    GETUTCDATE()
                FROM Products;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove the Inventory table when rolling back.
            migrationBuilder.DropTable(
                name: "Inventories");
        }
    }
}
