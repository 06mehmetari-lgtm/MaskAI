using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MaskAL.CloudPlatform.Infrastructure.Persistence;
using MaskAL.CloudPlatform.Domain.Repositories;
using MaskAL.CloudPlatform.Infrastructure.Persistence.Repositories;

namespace MaskAL.CloudPlatform;

public static class DependencyInjection
{
    public static IServiceCollection AddCloudPlatform(this IServiceCollection services, string connectionString)
    {
        // 1. Database
        services.AddDbContext<CloudDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions => 
            {
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorNumbersToAdd: null);
            }));

        // 2. MediatR
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

        // 3. Repositories
        services.AddScoped<ISimulationRepository, SimulationRepository>();

        // 4. SignalR (Core services, not the map)
        services.AddSignalR();

        return services;
    }
}
