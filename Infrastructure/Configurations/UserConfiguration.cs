using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Email).IsRequired().HasMaxLength(150);
        builder.HasIndex(user => user.Email).IsUnique();
        builder.Property(user => user.FullName).IsRequired().HasMaxLength(100);
        builder.Property(user => user.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(20);

        // A user owns at most one attendee profile and at most one organizer company.
        builder.HasOne(user => user.Attendee)
            .WithOne(attendee => attendee.User)
            .HasForeignKey<Attendee>(attendee => attendee.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(user => user.Organizer)
            .WithOne(organizer => organizer.User)
            .HasForeignKey<Organizer>(organizer => organizer.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
