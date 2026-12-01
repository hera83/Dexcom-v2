using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace api.Data.Configurations;

public class GlucoseReadingConfiguration : IEntityTypeConfiguration<GlucoseReading>
{
    // SQLite gemmer DateTime som tekst uden tidszone. Tidspunkterne er altid UTC, så de læses som UTC.
    private static readonly ValueConverter<DateTime, DateTime> Utc =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<GlucoseReading> builder)
    {
        builder.Property(x => x.Trend).HasMaxLength(20);

        builder.Property(x => x.Timestamp).HasConversion(Utc);
        builder.Property(x => x.CreatedAt).HasConversion(Utc);
        builder.Property(x => x.UpdatedAt).HasConversion(Utc);

        builder.HasOne(x => x.FamilyMember)
            .WithMany()
            .HasForeignKey(x => x.FamilyMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Samme måling gemmes aldrig to gange. Indexet bruges også til opslag pr. medlem og tidsrum.
        builder.HasIndex(x => new { x.FamilyMemberId, x.Timestamp }).IsUnique();
    }
}
