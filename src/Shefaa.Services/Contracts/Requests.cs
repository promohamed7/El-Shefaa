using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Accounts (BE1-06) ----
public record RegisterRequest(string Email, string Password, string FullName);

public record LoginRequest(string Email, string Password);

/// <summary>The ID token from Google's sign-in button.</summary>
public record GoogleLoginRequest(string IdToken);

/// <summary>How people can sign in: Google (with the client id the button needs) and/or email and password.</summary>
public record AuthProvidersDto(string? GoogleClientId, bool EmailSignUp);

public record RefreshRequest(string UserId, string RefreshToken);

public record ConfirmEmailRequest(string UserId, string Token);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

public record AuthResult(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken);

// ---- Profiles (BE1-10) ----
public record UpdateHealthProfileRequest(string? BloodType, string? ChronicConditions, string? CurrentMedications, bool IsPrivate);

public record DependentRequest(string Name);

public record DoctorProfileRequest(string Specialty, int? ExperienceYears);

public record PartnerProfileRequest(PartnerType PartnerType, string Name, double? LocationLat, double? LocationLng);

// ---- Verification and admin (BE1-09, BE1-11) ----
public record SubmitVerificationRequest(string FileUrl);

public record VerificationDecisionRequest(bool Approve, string? RejectionReason);

public record AccountStatusRequest(AccountStatus Status);

// ---- Ratings and reports (BE1-13) ----
public record ReviewRequest(string RevieweeId, int Rating);

public record ReportRequest(ReportTargetType TargetType, string TargetId, string Reason);

public record ReportDecisionRequest(bool Uphold);

public record OtpSendRequest(string PhoneNumber);

public record OtpVerifyRequest(string PhoneNumber, string Code);
