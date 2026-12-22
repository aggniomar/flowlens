using FlowLens.Application.Email;
using FlowLens.Application.Sync;
using FlowLens.Infrastructure.Persistence;
using FlowLens.Infrastructure.Providers;
using FlowLens.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;

namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API in memory: EF Core InMemory database instead of PostgreSQL, captured e-mails instead of SMTP.
/// One instance is shared by every test (Serilog's bootstrap logger can only be frozen once per process).
/// </summary>
public sealed class FlowLensApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"flowlens-tests-{Guid.NewGuid()}";

    public FakeEmailSender Emails { get; } = new();

    public FakeProviderApi ProviderApi { get; } = new();

    public FakeSyncScheduler SyncScheduler { get; } = new();

    public RivalRegistration RivalRegistration { get; } = new();

    public HttpClient CreateHttpsClient(bool handleCookies = true) => CreateClient(new WebApplicationFactoryClientOptions
    {
        // The refresh cookie is Secure: it is only stored and sent over https.
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = handleCookies,
        AllowAutoRedirect = false,
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "Host=not-used-by-tests");
        builder.UseSetting("BackgroundJobs:Enabled", "false");
        builder.UseSetting("Jwt:SigningKey", "tests-only-" + new string('k', 48));
        builder.UseSetting("RateLimiting:AuthPermitLimit", "10000");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName).AddInterceptors(RivalRegistration));

            services.RemoveAll<ISyncJobScheduler>();
            services.AddSingleton<ISyncJobScheduler>(SyncScheduler);
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);

            services.AddHttpClient(RepositoryLinkDetector.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => ProviderApi);
            services.AddHttpClient(GitProviderBase.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => ProviderApi);

            // Keep the 3 retries but without waiting between them, so tests stay fast.
            services.PostConfigureAll<HttpStandardResilienceOptions>(options => options.Retry.Delay = TimeSpan.Zero);
        });
    }

    /// <summary>Runs a synchronisation job the way the background worker does: its own scope, no logged-in user.</summary>
    public async Task RunSyncAsync(Guid syncJobId)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISyncOrchestrator>().RunAsync(syncJobId);
    }
}
