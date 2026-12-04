using Anthropic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Shefaa.Services.Admin;
using Shefaa.Services.Audit;
using Shefaa.Services.Auth;
using Shefaa.Services.Common;
using Shefaa.Services.Impact;
using Shefaa.Services.Moderation;
using Shefaa.Services.Profiles;
using Shefaa.Services.Verification;
using Shefaa.Services.Catalog;
using Shefaa.Services.Listings;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Storage;
using Shefaa.Services.Listings.Safety;
using Shefaa.Services.Listings.Handover;
using Shefaa.Services.Requests;
using Shefaa.Services.Chat;
using Shefaa.Services.Handovers;
using Shefaa.Services.Needs;
using Shefaa.Services.Ocr;
using Shefaa.Services.Consultations;
using Shefaa.Services.Notifications;
using Shefaa.Services.Blood;
using Shefaa.Services.Jobs;
using Shefaa.Services.Shortages;
using Shefaa.Services.Triage;

namespace Shefaa.Services;

/// <summary>Registration for the service layer (BE1, BE2 and BE3).</summary>
public static class DependencyInjection
{
    /// <summary>Binds the Jwt section and registers every service.</summary>
    public static IServiceCollection AddServicesLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton(configuration.GetSection("Google").Get<GoogleOptions>() ?? new GoogleOptions());
        services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();
        // Email: SendGrid when SendGrid:ApiKey is set (BE3-07), otherwise log the message (development only).
        var sendGrid = configuration.GetSection("SendGrid").Get<SendGridOptions>() ?? new SendGridOptions();
        services.AddScoped<IEmailSender>(sp => string.IsNullOrWhiteSpace(sendGrid.ApiKey)
            ? new LoggingEmailSender(sp.GetRequiredService<ILogger<LoggingEmailSender>>())
            : new SendGridEmailSender(sendGrid));
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IVerificationService, VerificationService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ITrustScoreService, TrustScoreService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<IImpactService, ImpactService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<ICatalogAdminService, CatalogAdminService>();
        services.AddScoped<IListingService, ListingService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton(new SafetyOptions());
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IListingSafetyRule, ExpiryRule>();
        services.AddScoped<IListingSafetyRule, BannedSubstanceRule>();
        services.AddScoped<IListingSafetyRule, ColdChainRule>();
        services.AddScoped<IListingSafetyRule, PartnerRule>();
        services.AddScoped<IListingSafetyService, ListingSafetyService>();
        services.AddSingleton<IHandoverStrategy, InPersonHandover>();
        services.AddSingleton<IHandoverStrategy, PickupHandover>();
        services.AddSingleton<IHandoverStrategy, PartnerPharmacyHandover>();
        services.AddSingleton<HandoverStrategyFactory>();
        services.AddSingleton(new RequestOptions());
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IHandoverService, HandoverService>();
        services.AddSingleton(new NeedOptions());
        services.AddScoped<INeedService, NeedService>();
        services.AddScoped<IPackScanService, PackScanService>();

        // ---- BE3: care and notifications ----
        services.AddScoped<IConsultationService, ConsultationService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
        services.AddScoped<INotificationChannel, InAppChannel>();
        services.AddScoped<INotificationChannel, EmailChannel>();
        services.AddScoped<INotificationChannel, SmsChannel>();
        services.AddSingleton(new NotificationOptions { AppBaseUrl = configuration["App:BaseUrl"] ?? string.Empty });
        services.TryAddSingleton<INotificationPusher, NullNotificationPusher>();
        services.AddScoped<IDonationNotifications, DonationNotifications>();
        services.AddSingleton(new BloodOptions());
        services.AddScoped<IBloodService, BloodService>();
        services.AddSingleton(new JobOptions());
        services.AddScoped<IMaintenanceJobs, MaintenanceJobs>();
        // Triage (BE3-09): Claude when Triage:ApiKey is set, otherwise the keyword rules only.
        var triage = configuration.GetSection("Triage").Get<TriageOptions>() ?? new TriageOptions();
        services.AddSingleton(triage);
        if (string.IsNullOrWhiteSpace(triage.ApiKey))
        {
            services.AddSingleton<ITriageModel, NoTriageModel>();
        }
        else
        {
            services.AddSingleton(new AnthropicClient { ApiKey = triage.ApiKey });
            services.AddSingleton<ITriageModel, ClaudeTriageModel>();
        }

        services.AddScoped<ITriageService, TriageService>();
        services.AddScoped<IShortageService, ShortageService>();

        // SMS: Twilio when Twilio:AccountSid is set, otherwise log the message (development only).
        var twilio = configuration.GetSection("Twilio").Get<TwilioOptions>() ?? new TwilioOptions();
        services.AddScoped<ISmsSender>(sp => string.IsNullOrWhiteSpace(twilio.AccountSid)
            ? new LoggingSmsSender(sp.GetRequiredService<ILogger<LoggingSmsSender>>())
            : new TwilioSmsSender(twilio));

        return services;
    }
}
