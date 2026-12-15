using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class IssueConfiguration : IEntityTypeConfiguration<Issue>
{
    public void Configure(EntityTypeBuilder<Issue> builder)
    {
        builder.ToTable("issues");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.State).HasMaxLength(20).IsRequired();
        builder.Property(e => e.Labels).HasMaxLength(2000);

        // Uniqueness = idempotence: collecting the same item twice updates it instead of adding a copy.
        builder.HasIndex(e => new { e.RepositoryId, e.Number }).IsUnique();
        builder.HasIndex(e => new { e.RepositoryId, e.CreatedAt });
        builder.HasOne<Repository>().WithMany().HasForeignKey(e => e.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
