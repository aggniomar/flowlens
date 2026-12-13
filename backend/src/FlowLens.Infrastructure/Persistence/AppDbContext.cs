using Microsoft.EntityFrameworkCore;

namespace FlowLens.Infrastructure.Persistence;

/// <summary>EF Core database context for FlowLens (PostgreSQL).</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
