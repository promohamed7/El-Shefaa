using Microsoft.AspNetCore.Identity;
using Shefaa.Core.Entities;
using Shefaa.Services.Common;

namespace Shefaa.Services.Auth;

/// <summary>Phone verification by one-time SMS code (BE1-14). Uses the built-in ASP.NET Identity phone token.</summary>
public interface IOtpService
{
    Task SendCodeAsync(string userId, string phoneNumber, CancellationToken ct = default);

    Task VerifyCodeAsync(string userId, string phoneNumber, string code, CancellationToken ct = default);
}

/// <inheritdoc />
public class OtpService(UserManager<ApplicationUser> users, ISmsSender sms) : IOtpService
{
    /// <inheritdoc />
    public async Task SendCodeAsync(string userId, string phoneNumber, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        var phone = phoneNumber.Trim();

        var set = await users.SetPhoneNumberAsync(user, phone);
        if (!set.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", set.Errors.Select(e => e.Description)));
        }

        var code = await users.GenerateChangePhoneNumberTokenAsync(user, phone);
        await sms.SendAsync(phone, $"Your Shefaa verification code is {code}.", ct);
    }

    /// <inheritdoc />
    public async Task VerifyCodeAsync(string userId, string phoneNumber, string code, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        // On success Identity sets PhoneNumberConfirmed = true.
        var result = await users.ChangePhoneNumberAsync(user, phoneNumber.Trim(), code.Trim());
        if (!result.Succeeded)
        {
            throw new BusinessRuleException("Invalid or expired verification code.");
        }
    }
}
