using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(eventEntity => eventEntity.Id);
        builder.Property(eventEntity => eventEntity.Title).IsRequired().HasMaxLength(100);
        builder.Property(eventEntity => eventEntity.Description).HasMaxLength(2000);
        builder.Property(eventEntity => eventEntity.Status).HasConversion<string>().HasMaxLength(20);

        // Public catalog: published events ordered by start date.
        builder.HasIndex(eventEntity => new { eventEntity.Status, eventEntity.StartDate });

        // Soft delete: deleted events are hidden from every query unless IgnoreQueryFilters() is used.
        builder.HasQueryFilter(eventEntity => !eventEntity.IsDeleted);
        builder.ToTable(table => table.HasCheckConstraint("CK_Events_EndDate", "\"EndDate\" > \"StartDate\""));

        // A venue or organizer with events cannot be deleted (history must be preserved).
        builder.HasOne(eventEntity => eventEntity.Venue)
            .WithMany(venue => venue.Events)
            .HasForeignKey(eventEntity => eventEntity.VenueId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(eventEntity => eventEntity.Organizer)
            .WithMany(organizer => organizer.Events)
            .HasForeignKey(eventEntity => eventEntity.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(eventEntity => eventEntity.Categories)
            .WithMany(category => category.Events)
            .UsingEntity(join => join.ToTable("EventCategories"));
    }
}
