using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FitX.Infrastructure.Identity;

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _settings;
    private readonly string _secretKey;   // scrubbed once; reused on every token sign

    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;

        // Strip whitespace + control chars before validation. Same scrub as
        // FitX.Infrastructure.DependencyInjection so the signing key + the
        // validation key always match byte-for-byte.
        _secretKey = new string((_settings.SecretKey ?? "")
            .Where(c => !char.IsWhiteSpace(c) && !char.IsControl(c))
            .ToArray());

        // HS256 needs ≥ 32 bytes of entropy. Fail fast on misconfigured envs so
        // we never silently sign tokens with an empty / placeholder key.
        if (_secretKey.Length < 32)
            throw new InvalidOperationException(
                "Jwt:SecretKey is missing or too short (need ≥32 chars). " +
                "Set it via `dotnet user-secrets set Jwt:SecretKey ...` (dev) " +
                "or the JWT__SECRETKEY env var (prod). See SECRETS.md.");
    }

    public (string token, DateTime expiresAt) CreateAccessToken(Users user, string roleName, long? coachId, long? traineeId)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new("gymId", user.GymId.ToString()),
            new("fullName", user.FullName),
            new("phone", user.PhoneNumber),
            new(ClaimTypes.Role, roleName)
        };

        if (!string.IsNullOrEmpty(user.Email))
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
        if (!string.IsNullOrEmpty(user.ProfileImageUrl))
            claims.Add(new Claim("avatar", user.ProfileImageUrl));
        if (coachId.HasValue)
            claims.Add(new Claim("coachId", coachId.Value.ToString()));
        if (traineeId.HasValue)
            claims.Add(new Claim("traineeId", traineeId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public string CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }
}
