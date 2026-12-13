using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    public void Configure(EntityTypeBuilder<Venue> builder)
    {
        builder.HasKey(venue => venue.Id);
        builder.Property(venue => venue.Name).IsRequired().HasMaxLength(100);
        builder.Property(venue => venue.Address).IsRequired().HasMaxLength(200);
        builder.Property(venue => venue.City).IsRequired().HasMaxLength(100);
        builder.HasIndex(venue => venue.City);
        builder.ToTable(table => table.HasCheckConstraint("CK_Venues_Capacity", "\"Capacity\" > 0"));

        // Reference data kept from the initial migration.
        builder.HasData(
            new Venue { Id = 1, Name = "Main Hall", Address = "1 Main Street", City = "New York", Capacity = 500 },
            new Venue { Id = 2, Name = "City Center", Address = "2 Center Street", City = "Boston", Capacity = 300 });
    }
}
