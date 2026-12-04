using Google.Apis.Auth;
using Shefaa.Services.Common;

namespace Shefaa.Services.Auth;

/// <summary>Google sign-in settings. With no client id, Google sign-in is off.</summary>
public class GoogleOptions
{
    /// <summary>The OAuth web client id from Google Cloud (not secret: the browser uses it too).</summary>
    public string ClientId { get; set; } = string.Empty;
}

/// <summary>Who Google says signed in.</summary>
public record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? Name);

/// <summary>Checks an ID token from Google's sign-in button.</summary>
public interface IGoogleTokenValidator
{
    /// <summary>Returns the identity, or throws <see cref="UnauthorizedException"/> when the token is not valid.</summary>
    Task<GoogleIdentity> ValidateAsync(string idToken, CancellationToken ct = default);
}

/// <summary>
/// Validates the token's signature against Google's published keys, its issuer and expiry, and that it was issued for
/// this site's client id, so a token minted for another site cannot sign in here.
/// </summary>
public class GoogleTokenValidator(GoogleOptions options) : IGoogleTokenValidator
{
    /// <inheritdoc />
    public async Task<GoogleIdentity> ValidateAsync(string idToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.ClientId))
        {
            throw new BusinessRuleException("Google sign-in is not set up.");
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [options.ClientId] });
            return new GoogleIdentity(payload.Subject, payload.Email, payload.EmailVerified, payload.Name);
        }
        catch (InvalidJwtException)
        {
            throw new UnauthorizedException("Google sign-in failed. Try again.");
        }
    }
}
