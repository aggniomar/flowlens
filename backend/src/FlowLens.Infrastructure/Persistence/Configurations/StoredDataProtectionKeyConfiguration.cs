using FlowLens.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class StoredDataProtectionKeyConfiguration : IEntityTypeConfiguration<StoredDataProtectionKey>
{
    public void Configure(EntityTypeBuilder<StoredDataProtectionKey> builder)
    {
        builder.ToTable("data_protection_keys");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.FriendlyName).HasMaxLength(200);
        builder.Property(e => e.Xml).IsRequired();
    }
}
