namespace Shefaa.Services.Auth;

/// <summary>Bound from the "Jwt" configuration section. Key must come from user-secrets or Key Vault.</summary>
public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    /// <summary>HMAC signing key, at least 32 characters.</summary>
    public string Key { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 14;
}
