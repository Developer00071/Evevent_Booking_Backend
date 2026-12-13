using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class AttendeeProfileConfiguration : IEntityTypeConfiguration<AttendeeProfile>
{
    public void Configure(EntityTypeBuilder<AttendeeProfile> builder)
    {
        // One-to-one with a shared primary key; the profile lives and dies with the attendee.
        builder.HasKey(profile => profile.AttendeeId);
        builder.Property(profile => profile.City).HasMaxLength(100);
        builder.Property(profile => profile.Bio).HasMaxLength(1000);
        builder.HasOne(profile => profile.Attendee)
            .WithOne(attendee => attendee.Profile)
            .HasForeignKey<AttendeeProfile>(profile => profile.AttendeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
