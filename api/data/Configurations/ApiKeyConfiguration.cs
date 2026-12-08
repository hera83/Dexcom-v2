using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace api.Data.Configurations;

public class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{
    // SQLite gemmer DateTime som tekst uden tidszone. Tidspunkterne er altid UTC, så de læses som UTC.
    private static readonly ValueConverter<DateTime, DateTime> Utc =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtc =
        new(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.KeyHash).HasMaxLength(64);
        builder.Property(x => x.KeyPreview).HasMaxLength(20);
        builder.Property(x => x.ContactName).HasMaxLength(200);
        builder.Property(x => x.ContactNote).HasMaxLength(1000);
        builder.HasIndex(x => x.KeyHash).IsUnique();

        builder.Property(x => x.ExpiresAtUtc).HasConversion(NullableUtc);
        builder.Property(x => x.RolledOverAtUtc).HasConversion(NullableUtc);
        builder.Property(x => x.CreatedAtUtc).HasConversion(Utc);
        builder.Property(x => x.UpdatedAtUtc).HasConversion(Utc);
    }
}
