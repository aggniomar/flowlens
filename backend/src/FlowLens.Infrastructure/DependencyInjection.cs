using System.Text;
using FlowLens.Application.Auth;
using FlowLens.Application.Common;
using FlowLens.Application.Credentials;
using FlowLens.Application.Email;
using FlowLens.Application.Metrics;
using FlowLens.Application.Profile;
using FlowLens.Application.Projects;
using FlowLens.Application.Providers;
using FlowLens.Application.Repositories;
using FlowLens.Application.Sync;
using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Auth;
using FlowLens.Infrastructure.Credentials;
using FlowLens.Infrastructure.Email;
using FlowLens.Infrastructure.Metrics;
using FlowLens.Infrastructure.Options;
using FlowLens.Infrastructure.Persistence;
using FlowLens.Infrastructure.Profile;
using FlowLens.Infrastructure.Projects;
using FlowLens.Infrastructure.Providers;
using FlowLens.Infrastructure.Repositories;
using FlowLens.Infrastructure.Security;
using FlowLens.Infrastructure.Sync;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Polly;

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
        services.AddOptions<KeyRingOptions>()
            .Bind(configuration.GetSection(KeyRingOptions.SectionName))
            .Validate(o => o.Secret.Length is 0 or >= 32, "DataProtection:Secret must be at least 32 characters.")
            .ValidateOnStart();
        if (configuration["DataProtection:Secret"] is { Length: > 0 })
        {
            services.AddOptions<KeyManagementOptions>().Configure<IServiceProvider>((options, provider) =>
            {
                options.XmlRepository = new DatabaseKeyRepository(provider.GetRequiredService<IServiceScopeFactory>());
                options.XmlEncryptor = new KeyRingCipher(provider);
            });
        }
        else if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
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
        services.AddOptions<BrevoOptions>()
            .Bind(configuration.GetSection(BrevoOptions.SectionName))
            .Validate(o => string.IsNullOrEmpty(o.ApiKey) || o.From.Contains('@', StringComparison.Ordinal), "Brevo:From must be the sender address verified in Brevo.")
            .ValidateOnStart();
        if (configuration["Brevo:ApiKey"] is { Length: > 0 })
        {
            services.AddHttpClient<IEmailSender, BrevoEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(15));
        }
        else
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }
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
            })
            // 3 retries with exponential backoff (+ jitter) on network errors, timeouts, 408, 429 and 5xx; Retry-After is
            // honoured. 10 s per attempt, 30 s in all. 401/403/404 are never retried: they are answers, not failures.
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
            });
        services.AddScoped<IRepositoryLinkDetector, RepositoryLinkDetector>();

        // Provider adapters (2.3). Tokens are encrypted with Data Protection before they are stored.
        services.AddOptions<GitHubOptions>().Bind(configuration.GetSection(GitHubOptions.SectionName));
        services.AddHttpClient(GitProviderBase.HttpClientName, client =>
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("FlowLens/1.0");
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                ConnectCallback = SsrfGuard.ConnectAsync,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            })
            // Same retry policy as the probe: the collection makes thousands of calls, a passing 5xx must not fail a resource.
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
            });
        services.AddScoped<IGitProvider, GitHubProvider>();
        services.AddScoped<IGitProvider, GitLabProvider>();
        services.AddScoped<IGitProviderFactory, GitProviderFactory>();
        services.AddSingleton<ITokenProtector, DataProtectionTokenProtector>();
        services.AddScoped<ICredentialService, CredentialService>();

        // Synchronisation (2.4).
        services.AddScoped<ISyncOrchestrator, SyncOrchestrator>();
        services.AddScoped<ISyncService, SyncService>();

        // Activity KPIs (2.5).
        services.AddScoped<IMetricsService, MetricsService>();

        // DORA metrics (3.1).
        services.AddOptions<DoraLevels>().Bind(configuration.GetSection(DoraLevels.SectionName));
        services.AddScoped<IDoraMetricsService, DoraMetricsService>();

        // Background worker (Hangfire, stored in PostgreSQL). Integration tests turn it off with
        // "BackgroundJobs:Enabled" = false and run the jobs themselves.
        if (configuration.GetValue("BackgroundJobs:Enabled", true))
        {
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));
            services.AddHangfireServer(options => options.WorkerCount = configuration.GetValue("BackgroundJobs:WorkerCount", 4));
            services.AddScoped<SyncJobRunner>();
            services.AddSingleton<ISyncJobScheduler, HangfireSyncJobScheduler>();
        }
        services.AddScoped<IProjectRepositoryService, ProjectRepositoryService>();

        return services;
    }
}
