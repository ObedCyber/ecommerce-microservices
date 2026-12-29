using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable("StockItems", table =>
        {
            table.HasCheckConstraint(
                "CK_StockItem_OnHand",
                "\"OnHand\" >= 0");

            table.HasCheckConstraint(
                "CK_StockItem_Reserved",
                "\"Reserved\" >= 0");

            table.HasCheckConstraint(
                "CK_StockItem_ReservedNotGreaterThanOnHand",
                "\"Reserved\" <= \"OnHand\"");
        });

        builder.HasKey(s => s.ProductId);

        builder.HasOne<Product>()
            .WithOne()
            .HasForeignKey<StockItem>(s => s.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(s => s.OnHand)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(s => s.Reserved)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(s => s.UpdatedAt)
            .IsRequired();

        builder.Ignore(s => s.Available);
    }
}
