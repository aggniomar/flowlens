using System.Text;
using FlowLens.Application.Auth;
using FlowLens.Application.Email;
using FlowLens.Application.Profile;
using FlowLens.Application.Projects;
using FlowLens.Application.Repositories;
using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Auth;
using FlowLens.Infrastructure.Email;
using FlowLens.Infrastructure.Options;
using FlowLens.Infrastructure.Persistence;
using FlowLens.Infrastructure.Profile;
using FlowLens.Infrastructure.Projects;
using FlowLens.Infrastructure.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace FlowLens.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers infrastructure services (database, Identity, tokens, e-mail).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:Default' is missing. Set it with 'dotnet user-secrets'.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                o => Encoding.UTF8.GetByteCount(o.SigningKey) >= 32,
                "Jwt:SigningKey must be at least 32 bytes. Set it with 'dotnet user-secrets'.")
            .ValidateOnStart();
        services.AddOptions<AppOptions>().Bind(configuration.GetSection(AppOptions.SectionName));
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.SectionName));

        var dataProtection = services.AddDataProtection().SetApplicationName("FlowLens");
        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddIdentityCore<User>(options =>
            {
                // EF-02
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;

                // EF-08
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;

                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        // EF-04: confirmation (and reset) links are valid for 24 hours.
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(24));

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TokenService>();
        services.AddSingleton<EmailTemplateRenderer>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<AccountEmails>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IProjectService, ProjectService>();

        // Repository link detection (2.2): every call leaves through an SSRF-protected client with a short timeout.
        services.AddOptions<DetectionOptions>().Bind(configuration.GetSection(DetectionOptions.SectionName));
        services.AddMemoryCache();
        services.AddHttpClient(RepositoryLinkDetector.HttpClientName, (provider, client) =>
            {
                var options = provider.GetRequiredService<IOptions<DetectionOptions>>().Value;
                client.Timeout = TimeSpan.FromSeconds(options.ProbeTimeoutSeconds);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("FlowLens/1.0");
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                // A redirect could lead to an address the guard has not checked: never follow one.
                AllowAutoRedirect = false,
                ConnectCallback = SsrfGuard.ConnectAsync,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            });
        services.AddScoped<IRepositoryLinkDetector, RepositoryLinkDetector>();
        services.AddScoped<IProjectRepositoryService, ProjectRepositoryService>();

        return services;
    }
}
