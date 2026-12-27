using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Interfaces.Services;
using WhenAll.Application.Services;
using WhenAll.Infrastructure.Persistence;
using WhenAll.Infrastructure.Repositories;
using WhenAll.Infrastructure.Security;

namespace WhenAll.Infrastructure;

// Dependency Injection pattern: registers EF Core, validated options, repositories, and security implementations.
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<WhenAllDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Options Pattern: validate JWT and cleanup settings immediately on startup to fail fast.
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RoomCleanupOptions>()
            .Bind(configuration.GetSection(RoomCleanupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IRoomCleanupService>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<RoomCleanupOptions>>().Value;
            return new RoomCleanupService(
                sp.GetRequiredService<IRoomRepository>(),
                opts.RetentionDaysAfterLastDay);
        });

        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<ICryptoTokenGenerator, CryptoTokenGenerator>();
        services.AddSingleton<ISecretHasher, Sha256SecretHasher>();

        return services;
    }
}
