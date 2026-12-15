using FlowLens.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.JobTitle).HasMaxLength(100).IsRequired();
        builder.Property(u => u.PhoneNumber).HasMaxLength(20);

        // Company information lives in the users table (CompanyName, CompanyIndustry, ...).
        builder.OwnsOne(u => u.Company, company =>
        {
            company.Property(c => c.Name).HasColumnName("CompanyName").HasMaxLength(200).IsRequired();
            company.Property(c => c.Industry).HasColumnName("CompanyIndustry").HasMaxLength(100).IsRequired();
            company.Property(c => c.Size).HasColumnName("CompanySize").HasMaxLength(20).IsRequired();
            company.Property(c => c.Country).HasColumnName("CompanyCountry").HasMaxLength(100).IsRequired();
            company.Property(c => c.City).HasColumnName("CompanyCity").HasMaxLength(100).IsRequired();
            company.Property(c => c.Address).HasColumnName("CompanyAddress").HasMaxLength(300).IsRequired();
            company.Property(c => c.Website).HasColumnName("CompanyWebsite").HasMaxLength(300);
            company.Property(c => c.LegalId).HasColumnName("CompanyLegalId").HasMaxLength(50);
        });
        builder.Navigation(u => u.Company).IsRequired();

        builder.HasMany(u => u.RefreshTokens)
            .WithOne()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
