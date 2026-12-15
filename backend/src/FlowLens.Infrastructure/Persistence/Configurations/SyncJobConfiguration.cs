using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class SyncJobConfiguration : IEntityTypeConfiguration<SyncJob>
{
    public void Configure(EntityTypeBuilder<SyncJob> builder)
    {
        builder.ToTable("sync_jobs");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.Trigger).HasConversion<string>().HasMaxLength(20);
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(j => j.Error).HasMaxLength(2000);
        builder.Property(j => j.Stats).HasColumnType("jsonb");

        builder.HasIndex(j => new { j.RepositoryId, j.CreatedAt });

        builder.HasOne(j => j.Repository).WithMany().HasForeignKey(j => j.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }
}
