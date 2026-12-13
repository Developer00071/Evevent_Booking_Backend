using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class AttendeeConfiguration : IEntityTypeConfiguration<Attendee>
{
    public void Configure(EntityTypeBuilder<Attendee> builder)
    {
        builder.HasKey(attendee => attendee.Id);
        builder.Property(attendee => attendee.FullName).IsRequired().HasMaxLength(100);
        builder.Property(attendee => attendee.Email).IsRequired().HasMaxLength(150);
        builder.HasIndex(attendee => attendee.Email).IsUnique();

        // Orders, tickets and reviews are financial / historical records: an attendee who has them cannot be deleted.
        builder.HasMany(attendee => attendee.Orders)
            .WithOne(order => order.Attendee)
            .HasForeignKey(order => order.AttendeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(attendee => attendee.Tickets)
            .WithOne(ticket => ticket.Attendee)
            .HasForeignKey(ticket => ticket.AttendeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
