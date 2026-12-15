using FlowLens.Domain.Repositories;
using FlowLens.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class ProviderCredentialConfiguration : IEntityTypeConfiguration<ProviderCredential>
{
    public void Configure(EntityTypeBuilder<ProviderCredential> builder)
    {
        builder.ToTable("provider_credentials");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Provider).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Host).HasMaxLength(ProviderCredential.HostMaxLength).IsRequired();
        builder.Property(c => c.ExternalLogin).HasMaxLength(255).IsRequired();
        builder.Property(c => c.EncryptedToken).IsRequired();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

        // One token per user and host, reused by every project of that user on that host.
        builder.HasIndex(c => new { c.UserId, c.Host }).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
