using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class OrganizerConfiguration : IEntityTypeConfiguration<Organizer>
{
    public void Configure(EntityTypeBuilder<Organizer> builder)
    {
        builder.HasKey(organizer => organizer.Id);
        builder.Property(organizer => organizer.CompanyName).IsRequired().HasMaxLength(100);
        builder.Property(organizer => organizer.ContactEmail).IsRequired().HasMaxLength(150);
        builder.Property(organizer => organizer.Phone).HasMaxLength(30);
        builder.HasIndex(organizer => organizer.ContactEmail).IsUnique();
    }
}
