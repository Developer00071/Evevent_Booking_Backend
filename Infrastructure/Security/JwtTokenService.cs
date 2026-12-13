using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Application.Abstractions.Security;
using Application.Options;
using Domain.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security;

public sealed class JwtTokenService(JwtOptions options, TimeProvider timeProvider) : ITokenService
{
    public const string AttendeeIdClaim = "attendee_id";
    public const string OrganizerIdClaim = "organizer_id";

    private readonly JsonWebTokenHandler handler = new();

    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(options.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("role", user.Role.ToString())
        };
        if (user.Attendee is not null)
        {
            claims.Add(new Claim(AttendeeIdClaim, user.Attendee.Id.ToString()));
        }
        if (user.Organizer is not null)
        {
            claims.Add(new Claim(OrganizerIdClaim, user.Organizer.Id.ToString()));
        }

        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(CreateSigningKey(options.Key), SecurityAlgorithms.HmacSha256)
        });
        return (token, expiresAt);
    }

    public string GenerateSecureToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));

    public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static SymmetricSecurityKey CreateSigningKey(string key) => new(Encoding.UTF8.GetBytes(key));
}
