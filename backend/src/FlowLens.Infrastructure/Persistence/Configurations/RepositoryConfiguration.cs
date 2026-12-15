using FlowLens.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class RepositoryConfiguration : IEntityTypeConfiguration<Repository>
{
    public void Configure(EntityTypeBuilder<Repository> builder)
    {
        builder.ToTable("repositories");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Provider).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Host).HasMaxLength(ProviderCredential.HostMaxLength).IsRequired();
        builder.Property(r => r.ExternalId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.FullPath).HasMaxLength(500).IsRequired();
        builder.Property(r => r.WebUrl).HasMaxLength(800).IsRequired();
        builder.Property(r => r.DefaultBranch).HasMaxLength(255);
        builder.Property(r => r.SyncMode).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.WebhookId).HasMaxLength(100);

        // One repository per project for the MVP.
        builder.HasIndex(r => r.ProjectId).IsUnique();
        // Finds "this repository is already in one of your projects" (EF-24) quickly.
        builder.HasIndex(r => new { r.Host, r.ExternalId });

        builder.HasOne(r => r.Project).WithMany().HasForeignKey(r => r.ProjectId).OnDelete(DeleteBehavior.Cascade);
        // Deleting a saved token keeps the repository; it simply has no token any more.
        builder.HasOne<ProviderCredential>().WithMany().HasForeignKey(r => r.CredentialId).OnDelete(DeleteBehavior.SetNull);
    }
}
