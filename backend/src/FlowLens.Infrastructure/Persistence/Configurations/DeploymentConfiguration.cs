using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class DeploymentConfiguration : IEntityTypeConfiguration<Deployment>
{
    public void Configure(EntityTypeBuilder<Deployment> builder)
    {
        builder.ToTable("deployments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.ExternalId).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Environment).HasMaxLength(255).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(30);
        builder.Property(e => e.Sha).HasMaxLength(64);

        // Uniqueness = idempotence: collecting the same item twice updates it instead of adding a copy.
        builder.HasIndex(e => new { e.RepositoryId, e.ExternalId }).IsUnique();
        builder.HasIndex(e => new { e.RepositoryId, e.CreatedAt });
        builder.HasOne<Repository>().WithMany().HasForeignKey(e => e.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
