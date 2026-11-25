using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shefaa.Services.Admin;
using Shefaa.Services.Audit;
using Shefaa.Services.Auth;
using Shefaa.Services.Common;
using Shefaa.Services.Moderation;
using Shefaa.Services.Profiles;
using Shefaa.Services.Verification;

namespace Shefaa.Services;

/// <summary>Registration for the BE1 service layer.</summary>
public static class DependencyInjection
{
    /// <summary>Binds the Jwt section and registers every BE1 service.</summary>
    public static IServiceCollection AddServicesLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailSender, LoggingEmailSender>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IVerificationService, VerificationService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ITrustScoreService, TrustScoreService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
