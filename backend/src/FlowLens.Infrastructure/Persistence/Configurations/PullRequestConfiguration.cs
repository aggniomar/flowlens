using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class PullRequestConfiguration : IEntityTypeConfiguration<PullRequest>
{
    public void Configure(EntityTypeBuilder<PullRequest> builder)
    {
        builder.ToTable("pull_requests");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.Title).HasMaxLength(1000).IsRequired();
        builder.Property(e => e.State).HasMaxLength(20).IsRequired();
        builder.Property(e => e.SourceBranch).HasMaxLength(255);
        builder.Property(e => e.TargetBranch).HasMaxLength(255);
        builder.Property(e => e.AuthorLogin).HasMaxLength(255);

        // Uniqueness = idempotence: collecting the same item twice updates it instead of adding a copy.
        builder.HasIndex(e => new { e.RepositoryId, e.Number }).IsUnique();
        builder.HasIndex(e => new { e.RepositoryId, e.MergedAt });
        builder.HasOne<Repository>().WithMany().HasForeignKey(e => e.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
