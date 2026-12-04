using Hangfire;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;
using Shefaa.Services.Jobs;

namespace Shefaa.API.Jobs;

/// <summary>Hangfire storage, server and schedules for the background jobs (BE3-08).</summary>
public static class HangfireSetup
{
    /// <summary>Hangfire keeps its job tables in the same PostgreSQL database, in the "hangfire" schema.</summary>
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, string connectionString)
    {
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

        services.AddHangfireServer();
        return services;
    }

    /// <summary>
    /// Registers the recurring jobs (idempotent: same ids on every start) and, in development, the dashboard at
    /// /hangfire. Times are Cairo time.
    /// </summary>
    public static WebApplication UseBackgroundJobs(this WebApplication app)
    {
        var jobs = app.Services.GetRequiredService<IRecurringJobManager>();
        var options = new RecurringJobOptions { TimeZone = CairoTimeZone() };

        jobs.AddOrUpdate<IMaintenanceJobs>("listing-expiry-reminders", j => j.SendExpiryRemindersAsync(CancellationToken.None), "0 9 * * *", options);
        jobs.AddOrUpdate<IMaintenanceJobs>("archive-expired", j => j.ArchiveExpiredAsync(CancellationToken.None), "30 0 * * *", options);
        jobs.AddOrUpdate<IMaintenanceJobs>("release-stale-reservations", j => j.ReleaseStaleReservationsAsync(CancellationToken.None), "*/15 * * * *", options);

        if (app.Environment.IsDevelopment())
        {
            // Local requests only (Hangfire's default filter). Never exposed in production.
            app.UseHangfireDashboard("/hangfire", new DashboardOptions { Authorization = [new LocalRequestsOnlyAuthorizationFilter()] });
        }

        return app;
    }

    private static TimeZoneInfo CairoTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
