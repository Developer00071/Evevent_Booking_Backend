using Application.Abstractions.Security;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Data;

/// <summary>
/// Demo accounts for trying the API (Development / demo only, never in production):
/// an admin, accounts for the demo organizers and for the demo attendees. All use the same demo password.
/// Runs only when there are no users yet; links accounts to existing demo profiles by email.
/// </summary>
public static class DemoUserSeeder
{
    public const string DemoPassword = "Demo123!";
    public const string AdminEmail = "admin@eventbooking.local";

    private static readonly string[] OrganizerEmails =
        ["contact@skyline-events.example", "hello@techworld.example", "info@artsoul.example"];

    private static readonly string[] AttendeeEmails =
        ["alice@example.com", "bob@example.com", "carol@example.com", "dave@example.com", "eve@example.com"];

    public static async Task SeedAsync(
        AppDbContext dbContext, IPasswordHasher passwordHasher, ILogger logger, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var passwordHash = passwordHasher.Hash(DemoPassword);
        User NewUser(string email, string fullName, UserRole role) => new()
        {
            Email = email,
            FullName = fullName,
            PasswordHash = passwordHash,
            Role = role,
            EmailConfirmed = true,
            CreatedAt = now
        };

        dbContext.Users.Add(NewUser(AdminEmail, "Platform Admin", UserRole.Admin));

        var organizers = await dbContext.Organizers
            .Where(organizer => OrganizerEmails.Contains(organizer.ContactEmail) && organizer.UserId == null)
            .ToListAsync(cancellationToken);
        foreach (var organizer in organizers)
        {
            var user = NewUser(organizer.ContactEmail, $"{organizer.CompanyName} Manager", UserRole.Organizer);
            user.Organizer = organizer;
            dbContext.Users.Add(user);
        }

        var attendees = await dbContext.Attendees
            .Where(attendee => AttendeeEmails.Contains(attendee.Email) && attendee.UserId == null)
            .ToListAsync(cancellationToken);
        foreach (var attendee in attendees)
        {
            var user = NewUser(attendee.Email, attendee.FullName, UserRole.Attendee);
            user.Attendee = attendee;
            dbContext.Users.Add(user);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo accounts seeded: 1 admin, {Organizers} organizers, {Attendees} attendees.",
            organizers.Count, attendees.Count);
    }
}
