using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.HasKey(ticket => ticket.Id);
        builder.HasIndex(ticket => ticket.Code).IsUnique();
        builder.Property(ticket => ticket.Price).HasPrecision(10, 2);
        builder.Property(ticket => ticket.Version).IsRowVersion();
        builder.HasQueryFilter(ticket => !ticket.TicketType.Event.IsDeleted);

        // Tickets are part of the order.
        builder.HasOne(ticket => ticket.Order)
            .WithMany(order => order.Tickets)
            .HasForeignKey(ticket => ticket.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // A ticket type that has sold tickets cannot be removed.
        builder.HasOne(ticket => ticket.TicketType)
            .WithMany(ticketType => ticketType.Tickets)
            .HasForeignKey(ticket => ticket.TicketTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
