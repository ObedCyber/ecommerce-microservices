using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public class ReservationLineConfiguration
    : IEntityTypeConfiguration<ReservationLine>
{
    public void Configure(EntityTypeBuilder<ReservationLine> builder)
    {
        builder.ToTable("ReservationLines", table =>
        {
            table.HasCheckConstraint(
                "CK_ReservationLine_Quantity",
                "\"Quantity\" > 0");
        });

        builder.HasKey(rl => new
        {
            rl.ReservationId,
            rl.ProductId
        });

        builder.HasOne<Reservation>()
            .WithMany()
            .HasForeignKey(rl => rl.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(rl => rl.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(rl => rl.Quantity)
            .IsRequired();

        builder.HasIndex(rl => rl.ProductId);
    }
}