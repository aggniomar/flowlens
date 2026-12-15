using FlowLens.Application.Common;
using FlowLens.Domain.Projects;
using FlowLens.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlowLens.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for FlowLens (PostgreSQL). Includes the ASP.NET Core Identity user tables (no roles).
/// Entities owned by a user are filtered on the current user (EF-17): another user's data is simply not found.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : IdentityUserContext<User, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Project> Projects => Set<Project>();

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
    }
}
