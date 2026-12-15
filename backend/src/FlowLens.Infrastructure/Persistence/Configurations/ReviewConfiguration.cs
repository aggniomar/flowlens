using FlowLens.Domain.Activity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowLens.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("reviews");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.ExternalId).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ReviewerLogin).HasMaxLength(255);
        builder.Property(e => e.State).HasMaxLength(30).IsRequired();

        // Uniqueness = idempotence: collecting the same item twice updates it instead of adding a copy.
        builder.HasIndex(e => new { e.PullRequestId, e.ExternalId }).IsUnique();

        builder.HasOne<PullRequest>().WithMany().HasForeignKey(e => e.PullRequestId).OnDelete(DeleteBehavior.Cascade);
    }
}
