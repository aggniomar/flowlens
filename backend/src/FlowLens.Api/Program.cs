using System.Globalization;
using System.Threading.RateLimiting;
using FlowLens.Api.Auth;
using FlowLens.Api.Common;
using FlowLens.Application;
using FlowLens.Application.Common;
using FlowLens.Infrastructure;
using FlowLens.Infrastructure.Auth;
using FlowLens.Infrastructure.Options;
using FlowLens.Infrastructure.Persistence;
using FluentValidation;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture));

    // Render gives the public address of the service: links in e-mails use it unless App__FrontendUrl is set.
    if (builder.Configuration["RENDER_EXTERNAL_URL"] is { Length: > 0 } publicUrl
        && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("App__FrontendUrl")))
    {
        builder.Configuration["App:FrontendUrl"] = publicUrl;
    }

    // Without a permanent place for them, the keys would be lost at each restart, and every saved token with them.
    if (builder.Environment.IsProduction()
        && string.IsNullOrEmpty(builder.Configuration["DataProtection:Secret"])
        && string.IsNullOrEmpty(builder.Configuration["DataProtection:KeysPath"]))
    {
        throw new InvalidOperationException("Set DataProtection__Secret (32 characters or more) or DataProtection__KeysPath.");
    }

    ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("fr");

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ValidationFilter>();
        // Required fields are checked by FluentValidation (French messages), not by MVC.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    });
    builder.Services.AddOpenApi();
    builder.Services.AddProblemDetails();
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database");

    // JWT access tokens (EF-07). Options are read lazily so tests and user-secrets can override them.
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IOptions<JwtOptions>>((options, jwt) =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Value.Issuer,
                ValidAudience = jwt.Value.Audience,
                IssuerSigningKey = TokenService.CreateSigningKey(jwt.Value.SigningKey),
                ValidateIssuerSigningKey = true,
                NameClaimType = JwtRegisteredClaimNames.Sub,
                ClockSkew = TimeSpan.FromSeconds(30),
            };
        });
    builder.Services.AddAuthorization();

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(RateLimitPolicies.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimiting:AuthPermitLimit", 10),
                Window = TimeSpan.FromMinutes(1),
            }));
    });

    const string FrontendCorsPolicy = "Frontend";
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5173"];
    builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

    // Behind a hosting proxy, the visitor's address and "https" arrive in headers. Only turned on where the app
    // cannot be reached without the proxy: otherwise a visitor could forge them.
    var behindProxy = builder.Configuration.GetValue("ReverseProxy:Enabled", false);
    if (behindProxy)
    {
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    var app = builder.Build();

    if (app.Configuration.GetValue("Database:MigrateOnStart", false))
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    if (behindProxy)
    {
        app.UseForwardedHeaders();
    }

    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();

        // Lists the background jobs and can relaunch them: local requests only, never in production.
        if (app.Configuration.GetValue("BackgroundJobs:Enabled", true))
        {
            app.UseHangfireDashboard("/hangfire");
        }
    }

    app.UseHttpsRedirection();

    // In the Docker image the built site is in wwwroot; in development Vite serves it and this is skipped.
    var servesSite = File.Exists(Path.Combine(app.Environment.WebRootPath ?? string.Empty, "index.html"));
    if (servesSite)
    {
        app.UseStaticFiles();
    }

    app.UseCors(FrontendCorsPolicy);
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health");
    app.MapControllers();
    if (servesSite)
    {
        // Any other address is a page of the site (React Router shows it), except unknown API routes.
        app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound));
        app.MapFallbackToFile("index.html");
    }

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "FlowLens API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>Entry point marker, used by integration tests (WebApplicationFactory).</summary>
public partial class Program;
