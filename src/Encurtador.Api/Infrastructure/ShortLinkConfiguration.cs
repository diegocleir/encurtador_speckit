using Encurtador.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Encurtador.Api.Infrastructure;

public sealed class ShortLinkConfiguration : IEntityTypeConfiguration<ShortLink>
{
    public void Configure(EntityTypeBuilder<ShortLink> builder)
    {
        builder.ToTable("Links");

        // PK + UNIQUE em Code; comparações no PostgreSQL são caso-sensíveis por padrão
        // ("Promo" e "promo" coexistem conforme RF-3).
        builder.HasKey(link => link.Code);
        builder.Property(link => link.Code).HasColumnType("text");

        builder.Property(link => link.DestinationUrl).HasColumnType("text").IsRequired();

        builder.Property(link => link.AccessCount).HasDefaultValue(0L);

        builder.Property(link => link.ExpiresAt).HasColumnType("timestamp with time zone");
        builder.Property(link => link.CreatedAt).HasColumnType("timestamp with time zone");
    }
}
