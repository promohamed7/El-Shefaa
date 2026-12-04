using FluentValidation;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Blood types accepted across the platform (FR-007, BE1-08).</summary>
public static class BloodTypes
{
    public static readonly string[] All = [.. Shefaa.Core.Constants.BloodGroups.All]; // one list for the platform (BE3-06)
}

/// <summary>Shared password rule for registration and reset (BE1-08).</summary>
internal static class PasswordRules
{
    public static void Apply<T>(IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(8).MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
}

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        PasswordRules.Apply(RuleFor(x => x.Password));
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class GoogleLoginRequestValidator : AbstractValidator<GoogleLoginRequest>
{
    public GoogleLoginRequestValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(4096);
    }
}

public class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class ConfirmEmailRequestValidator : AbstractValidator<ConfirmEmailRequest>
{
    public ConfirmEmailRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Token).NotEmpty();
    }
}

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Token).NotEmpty();
        PasswordRules.Apply(RuleFor(x => x.NewPassword));
    }
}

public class UpdateHealthProfileRequestValidator : AbstractValidator<UpdateHealthProfileRequest>
{
    public UpdateHealthProfileRequestValidator()
    {
        RuleFor(x => x.BloodType)
            .Must(bt => bt is null || BloodTypes.All.Contains(bt))
            .WithMessage("Blood type must be one of A+, A-, B+, B-, AB+, AB-, O+, O-.");
        RuleFor(x => x.ChronicConditions).MaximumLength(2000);
        RuleFor(x => x.CurrentMedications).MaximumLength(2000);
    }
}

public class DependentRequestValidator : AbstractValidator<DependentRequest>
{
    public DependentRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public class DoctorProfileRequestValidator : AbstractValidator<DoctorProfileRequest>
{
    public DoctorProfileRequestValidator()
    {
        RuleFor(x => x.Specialty).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ExperienceYears).InclusiveBetween(0, 70).When(x => x.ExperienceYears.HasValue);
    }
}

public class PartnerProfileRequestValidator : AbstractValidator<PartnerProfileRequest>
{
    public PartnerProfileRequestValidator()
    {
        RuleFor(x => x.PartnerType).IsInEnum();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LocationLat).InclusiveBetween(-90.0, 90.0).When(x => x.LocationLat.HasValue);
        RuleFor(x => x.LocationLng).InclusiveBetween(-180.0, 180.0).When(x => x.LocationLng.HasValue);
    }
}

public class SubmitVerificationRequestValidator : AbstractValidator<SubmitVerificationRequest>
{
    public SubmitVerificationRequestValidator()
    {
        RuleFor(x => x.FileUrl)
            .NotEmpty()
            .MaximumLength(2048)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .WithMessage("File URL must be an absolute https link.");
    }
}

public class VerificationDecisionRequestValidator : AbstractValidator<VerificationDecisionRequest>
{
    public VerificationDecisionRequestValidator()
    {
        RuleFor(x => x.RejectionReason).MaximumLength(1000);
    }
}

public class AccountStatusRequestValidator : AbstractValidator<AccountStatusRequest>
{
    public AccountStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}

public class ReviewRequestValidator : AbstractValidator<ReviewRequest>
{
    public ReviewRequestValidator()
    {
        RuleFor(x => x.RevieweeId).NotEmpty();
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
    }
}

public class ReportRequestValidator : AbstractValidator<ReportRequest>
{
    public ReportRequestValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum();
        RuleFor(x => x.TargetId).NotEmpty().MaximumLength(450);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public class OtpSendRequestValidator : AbstractValidator<OtpSendRequest>
{
    public OtpSendRequestValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^\+[1-9]\d{7,14}$")
            .WithMessage("Use international format, for example +201234567890.");
    }
}

public class OtpVerifyRequestValidator : AbstractValidator<OtpVerifyRequest>
{
    public OtpVerifyRequestValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^\+[1-9]\d{7,14}$")
            .WithMessage("Use international format, for example +201234567890.");
        RuleFor(x => x.Code).NotEmpty().Matches(@"^\d{6}$").WithMessage("The code must be 6 digits.");
    }
}
