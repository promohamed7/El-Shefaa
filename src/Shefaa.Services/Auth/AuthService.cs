using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Auth;

/// <summary>Account lifecycle: registration, email confirmation, sign-in, refresh and password reset (BE1-06).</summary>
public interface IAuthService
{
    Task RegisterAsync(RegisterRequest request, string baseUrl, CancellationToken ct = default);

    Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken ct = default);

    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct = default);

    /// <summary>
    /// Signs in with Google. The first time it creates the account (or links an existing one with the same email);
    /// Google has already checked the email, so no confirmation email is needed.
    /// </summary>
    Task<AuthResult> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct = default);

    Task<AuthResult> RefreshAsync(RefreshRequest request, CancellationToken ct = default);

    Task ForgotPasswordAsync(ForgotPasswordRequest request, string baseUrl, CancellationToken ct = default);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);
}

/// <inheritdoc />
public class AuthService(
    UserManager<ApplicationUser> users,
    ITokenService tokens,
    IEmailSender mailer,
    IOptions<JwtOptions> options,
    IGoogleTokenValidator google) : IAuthService
{
    private const string LoginProvider = "Shefaa";
    private const string GoogleProvider = "Google";
    private const string RefreshTokenName = "RefreshToken";

    private readonly JwtOptions _jwt = options.Value;

    /// <inheritdoc />
    public async Task RegisterAsync(RegisterRequest request, string baseUrl, CancellationToken ct = default)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = InputSanitizer.Clean(request.FullName),
        };

        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(user, Roles.DonorSeeker);

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var link = $"{baseUrl}/confirm-email?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";
        await mailer.SendAsync(email, "Confirm your Shefaa account", $"Confirm your email: {link}", ct);
    }

    /// <inheritdoc />
    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(request.UserId)
            ?? throw new BusinessRuleException("Invalid confirmation link.");

        var result = await users.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException("Invalid or expired confirmation link.");
        }
    }

    /// <inheritdoc />
    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (user.AccountStatus is AccountStatus.Suspended or AccountStatus.Blocked)
        {
            throw new ForbiddenException("This account cannot sign in.");
        }

        if (await users.IsLockedOutAsync(user))
        {
            throw new ForbiddenException("Account is temporarily locked. Try again later.");
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.EmailConfirmed)
        {
            throw new ForbiddenException("Confirm your email before signing in.");
        }

        await users.ResetAccessFailedCountAsync(user);
        return await IssueTokensAsync(user);
    }

    /// <inheritdoc />
    public async Task<AuthResult> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct = default)
    {
        var identity = await google.ValidateAsync(request.IdToken, ct);
        if (!identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email))
        {
            throw new ForbiddenException("This Google account has no confirmed email.");
        }

        var user = await users.FindByLoginAsync(GoogleProvider, identity.Subject);
        if (user is null)
        {
            // Same email as an existing account: Google proves the person owns it, so the two are joined.
            user = await users.FindByEmailAsync(identity.Email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = identity.Email,
                    Email = identity.Email,
                    EmailConfirmed = true,
                    FullName = InputSanitizer.Clean(
                        string.IsNullOrWhiteSpace(identity.Name) ? identity.Email.Split('@')[0] : identity.Name),
                };
                Check(await users.CreateAsync(user));
                Check(await users.AddToRoleAsync(user, Roles.DonorSeeker));
            }
            else if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                Check(await users.UpdateAsync(user));
            }

            Check(await users.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, identity.Subject, "Google")));
        }

        if (user.AccountStatus is AccountStatus.Suspended or AccountStatus.Blocked)
        {
            throw new ForbiddenException("This account cannot sign in.");
        }

        return await IssueTokensAsync(user);
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }

    /// <inheritdoc />
    public async Task<AuthResult> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(request.UserId)
            ?? throw new UnauthorizedException("Invalid refresh token.");

        var stored = await users.GetAuthenticationTokenAsync(user, LoginProvider, RefreshTokenName);
        var parts = stored?.Split('|');
        var valid = parts is { Length: 2 }
            && DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expires)
            && expires > DateTime.UtcNow
            && parts[1] == TokenService.Hash(request.RefreshToken);

        if (!valid)
        {
            throw new UnauthorizedException("Invalid or expired refresh token.");
        }

        if (user.AccountStatus is AccountStatus.Suspended or AccountStatus.Blocked)
        {
            throw new ForbiddenException("This account cannot sign in.");
        }

        // Rotation: the old refresh token is replaced by the new one inside IssueTokensAsync.
        return await IssueTokensAsync(user);
    }

    /// <inheritdoc />
    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, string baseUrl, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());

        // Always return success so the response does not reveal which emails are registered.
        if (user is null)
        {
            return;
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var link = $"{baseUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";
        await mailer.SendAsync(user.Email!, "Reset your Shefaa password", $"Reset your password: {link}", ct);
    }

    /// <inheritdoc />
    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim())
            ?? throw new BusinessRuleException("Invalid reset request.");

        var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        // Sign out every existing session by dropping the stored refresh token.
        await users.RemoveAuthenticationTokenAsync(user, LoginProvider, RefreshTokenName);
    }

    private async Task<AuthResult> IssueTokensAsync(ApplicationUser user)
    {
        var roles = await users.GetRolesAsync(user);
        var access = tokens.CreateAccessToken(user, roles, out var accessExpires);

        var refresh = tokens.CreateRefreshToken();
        var refreshExpires = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays);
        await users.SetAuthenticationTokenAsync(
            user,
            LoginProvider,
            RefreshTokenName,
            $"{refreshExpires:O}|{TokenService.Hash(refresh)}");

        return new AuthResult(access, accessExpires, refresh);
    }
}
