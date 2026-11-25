using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shefaa.Core.Interfaces;

namespace Shefaa.Data;

/// <summary>Registration for the data layer.</summary>
public static class DependencyInjection
{
    /// <summary>Adds <see cref="ShefaaDbContext"/> on SQL Server and the Unit of Work.</summary>
    public static IServiceCollection AddDataLayer(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ShefaaDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
