using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> builder)
    {
        builder.HasKey(ticketType => ticketType.Id);
        builder.Property(ticketType => ticketType.Name).IsRequired().HasMaxLength(100);
        builder.Property(ticketType => ticketType.Price).HasPrecision(10, 2);
        builder.Property(ticketType => ticketType.Version).IsRowVersion();
        builder.HasIndex(ticketType => new { ticketType.EventId, ticketType.Name }).IsUnique();
        builder.HasQueryFilter(ticketType => !ticketType.Event.IsDeleted);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_TicketTypes_Price", "\"Price\" >= 0");
            table.HasCheckConstraint("CK_TicketTypes_Quantity", "\"Quantity\" >= 0");
            table.HasCheckConstraint("CK_TicketTypes_SoldCount", "\"SoldCount\" <= \"Quantity\"");
            table.HasCheckConstraint("CK_TicketTypes_SoldCountNonNegative", "\"SoldCount\" >= 0");
        });

        // Ticket types belong to the event: removing an event row removes its ticket types.
        builder.HasOne(ticketType => ticketType.Event)
            .WithMany(eventEntity => eventEntity.TicketTypes)
            .HasForeignKey(ticketType => ticketType.EventId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
