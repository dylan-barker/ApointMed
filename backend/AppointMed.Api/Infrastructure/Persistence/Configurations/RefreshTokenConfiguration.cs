using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens", table =>
        {
            table.HasCheckConstraint("ck_refresh_tokens_expiry_after_creation", "\"ExpiresAtUtc\" > \"CreatedAtUtc\"");
        });

        builder.HasKey(refreshToken => refreshToken.Id);
        builder.Property(refreshToken => refreshToken.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(refreshToken => refreshToken.ReplacedByTokenHash).HasMaxLength(128);

        builder.HasIndex(refreshToken => refreshToken.TokenHash).IsUnique();
        builder.HasIndex(refreshToken => new { refreshToken.UserId, refreshToken.FamilyId });

        builder.HasOne(refreshToken => refreshToken.User)
            .WithMany()
            .HasForeignKey(refreshToken => refreshToken.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ConfigureAudit();
    }
}
