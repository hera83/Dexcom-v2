using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace api.Data.Configurations;

public class FamilyMemberConfiguration : IEntityTypeConfiguration<FamilyMember>
{
    // SQLite gemmer DateTime som tekst uden tidszone. Tidspunkterne er altid UTC, så de læses som UTC.
    private static readonly ValueConverter<DateTime, DateTime> Utc =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtc =
        new(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    public void Configure(EntityTypeBuilder<FamilyMember> builder)
    {
        // NOCASE: navnet er unikt i familien uden forskel på store og små bogstaver (kun a-z, ikke æ, ø og å).
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("NOCASE");
        builder.Property(x => x.AccountNameEncrypted).HasMaxLength(1200);
        builder.Property(x => x.PasswordEncrypted).HasMaxLength(1200);
        builder.Property(x => x.SessionIdEncrypted).HasMaxLength(200);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.StatusReason).HasConversion<string>().HasMaxLength(30);

        builder.Property(x => x.StatusChangedAtUtc).HasConversion(Utc);
        builder.Property(x => x.LastReadingAtUtc).HasConversion(NullableUtc);
        builder.Property(x => x.LastSyncAtUtc).HasConversion(NullableUtc);
        builder.Property(x => x.NextSyncAtUtc).HasConversion(Utc);
        builder.Property(x => x.LastGapCheckAtUtc).HasConversion(NullableUtc);
        builder.Property(x => x.LastLoginAttemptAtUtc).HasConversion(NullableUtc);
        builder.Property(x => x.CreatedAtUtc).HasConversion(Utc);
        builder.Property(x => x.UpdatedAtUtc).HasConversion(Utc);

        builder.HasOne(x => x.ApiKey)
            .WithMany()
            .HasForeignKey(x => x.ApiKeyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.ApiKeyId, x.Name }).IsUnique();

        // En Dexcom-konto kan kun være medlem én gang i alt, så den aldrig hentes to gange.
        builder.HasIndex(x => x.DexcomAccountId).IsUnique();

        // Workerens opslag af medlemmer, der skal hentes.
        builder.HasIndex(x => new { x.Status, x.NextSyncAtUtc });
    }
}
