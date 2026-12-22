using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.LastCommitSha).HasMaxLength(64);
        builder.Property(e => e.Name).HasMaxLength(255).IsRequired();

        // Uniqueness = idempotence: collecting the same item twice updates it instead of adding a copy.
        builder.HasIndex(e => new { e.RepositoryId, e.Name }).IsUnique();

        builder.HasOne<Repository>().WithMany().HasForeignKey(e => e.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
