using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(order => order.TotalAmount).HasPrecision(12, 2);

        // Optimistic concurrency: prevents "pay" and "expire" from overwriting each other.
        builder.Property(order => order.Version).IsRowVersion();

        // Used by the background job that expires pending orders.
        builder.HasIndex(order => new { order.Status, order.CreatedAt });
        builder.ToTable(table => table.HasCheckConstraint("CK_Orders_TotalAmount", "\"TotalAmount\" >= 0"));
    }
}
