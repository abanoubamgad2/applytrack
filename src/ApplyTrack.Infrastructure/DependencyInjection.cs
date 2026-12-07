using ApplyTrack.Domain.Security;
using ApplyTrack.Infrastructure.Persistence;
using ApplyTrack.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ApplyTrack.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Everything the API needs from the outside world: the database and the two
    /// security services. Swapping the database means changing the UseSqlite call
    /// here and the connection string, nothing else.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' is not configured. Set it in appsettings.Development.json or with the ConnectionStrings__Default environment variable.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Key) && options.Key.Length >= 32,
                "Jwt:Key must be set and at least 32 characters long. Set it in appsettings.Development.json (development only) " +
                "or with the Jwt__Key environment variable.")
            .ValidateOnStart();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        return services;
    }
}
