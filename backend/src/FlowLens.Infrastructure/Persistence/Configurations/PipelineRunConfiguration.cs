using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class PipelineRunConfiguration : IEntityTypeConfiguration<PipelineRun>
{
    public void Configure(EntityTypeBuilder<PipelineRun> builder)
    {
        builder.ToTable("pipeline_runs");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.ExternalId).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(255);
        builder.Property(e => e.Branch).HasMaxLength(255);
        builder.Property(e => e.Conclusion).HasMaxLength(30);

        // Uniqueness = idempotence: collecting the same item twice updates it instead of adding a copy.
        builder.HasIndex(e => new { e.RepositoryId, e.ExternalId }).IsUnique();
        builder.HasIndex(e => new { e.RepositoryId, e.Branch, e.FinishedAt });
        builder.HasOne<Repository>().WithMany().HasForeignKey(e => e.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
