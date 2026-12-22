using FlowLens.Application.Common;
using FlowLens.Domain.Activity;
using FlowLens.Domain.Projects;
using FlowLens.Domain.Repositories;
using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlowLens.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for FlowLens (PostgreSQL). Includes the ASP.NET Core Identity user tables (no roles).
/// Entities owned by a user are filtered on the current user (EF-17): another user's data is simply not found.
/// Background jobs, which have no current user, must call <c>IgnoreQueryFilters()</c> explicitly.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : IdentityUserContext<User, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProviderCredential> ProviderCredentials => Set<ProviderCredential>();

    public DbSet<Repository> Repositories => Set<Repository>();

    public DbSet<SyncJob> SyncJobs => Set<SyncJob>();

    public DbSet<SyncCursor> SyncCursors => Set<SyncCursor>();

    public DbSet<Commit> Commits => Set<Commit>();

    public DbSet<PullRequest> PullRequests => Set<PullRequest>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<PipelineRun> PipelineRuns => Set<PipelineRun>();

    public DbSet<Deployment> Deployments => Set<Deployment>();

    public DbSet<Release> Releases => Set<Release>();

    public DbSet<Issue> Issues => Set<Issue>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<StoredDataProtectionKey> DataProtectionKeys => Set<StoredDataProtectionKey>();

    /// <summary>Read by EF Core on every query, so the filter always uses the user of the current request.</summary>
    private Guid? CurrentUserId => currentUser.UserId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.Entity<Project>().HasQueryFilter(p => p.UserId == CurrentUserId);
        builder.Entity<ProviderCredential>().HasQueryFilter(c => c.UserId == CurrentUserId);
        builder.Entity<Repository>().HasQueryFilter(r => r.Project.UserId == CurrentUserId);
        builder.Entity<SyncJob>().HasQueryFilter(j => j.Repository.Project.UserId == CurrentUserId);
    }
}
