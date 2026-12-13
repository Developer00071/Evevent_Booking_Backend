using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(review => review.Id);
        builder.Property(review => review.Comment).HasMaxLength(1000);

        // One review per attendee per event.
        builder.HasIndex(review => new { review.EventId, review.AttendeeId }).IsUnique();
        builder.HasQueryFilter(review => !review.Event.IsDeleted);
        builder.ToTable(table => table.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" BETWEEN 1 AND 5"));

        builder.HasOne(review => review.Event)
            .WithMany(eventEntity => eventEntity.Reviews)
            .HasForeignKey(review => review.EventId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(review => review.Attendee)
            .WithMany(attendee => attendee.Reviews)
            .HasForeignKey(review => review.AttendeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
