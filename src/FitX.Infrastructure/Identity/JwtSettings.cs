namespace FitX.Infrastructure.Identity;

public class JwtSettings
{
    // Default everything to empty string (not `default!`). A missing config key
    // then produces a clean "" we can validate against, instead of a surprise
    // NullReferenceException deep in System.Text.Encoding.
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public int AccessTokenExpirationMinutes { get; set; } = 60;
    public int RefreshTokenExpirationDays { get; set; } = 14;
}
