using ECommerceRevision_API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerceRevision_API.Configurations;

public class InventoryConfiguration :
    IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        // Primary key
        builder.HasKey(inventory => inventory.InventoryId);

        // Available stock
        builder.Property(inventory => inventory.AvailableStock)
            .IsRequired()
            .HasDefaultValue(0);

        // Reorder level
        builder.Property(inventory => inventory.ReorderLevel)
            .IsRequired()
            .HasDefaultValue(5);

        // Last updated
        builder.Property(inventory => inventory.LastUpdated)
            .IsRequired();

        // Product and Inventory: One-to-One relationship
        builder.HasOne(inventory => inventory.Product)
            .WithOne(product => product.Inventory)
            .HasForeignKey<Inventory>(
                inventory => inventory.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // One inventory record per product
        builder.HasIndex(inventory => inventory.ProductId)
            .IsUnique();

        // Prevent negative stock and reorder levels
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Inventories_AvailableStock",
                "[AvailableStock] >= 0");

            table.HasCheckConstraint(
                "CK_Inventories_ReorderLevel",
                "[ReorderLevel] >= 0");
        });
    }
}