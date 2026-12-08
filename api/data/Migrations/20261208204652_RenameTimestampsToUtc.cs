using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.data.Migrations
{
    /// <inheritdoc />
    public partial class RenameTimestampsToUtc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "GlucoseReadings",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "Timestamp",
                table: "GlucoseReadings",
                newName: "TimestampUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "GlucoseReadings",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_GlucoseReadings_FamilyMemberId_Timestamp",
                table: "GlucoseReadings",
                newName: "IX_GlucoseReadings_FamilyMemberId_TimestampUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "FamilyMembers",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "StatusChangedAt",
                table: "FamilyMembers",
                newName: "StatusChangedAtUtc");

            migrationBuilder.RenameColumn(
                name: "NextSyncAt",
                table: "FamilyMembers",
                newName: "NextSyncAtUtc");

            migrationBuilder.RenameColumn(
                name: "LastSyncAt",
                table: "FamilyMembers",
                newName: "LastSyncAtUtc");

            migrationBuilder.RenameColumn(
                name: "LastReadingAt",
                table: "FamilyMembers",
                newName: "LastReadingAtUtc");

            migrationBuilder.RenameColumn(
                name: "LastLoginAttemptAt",
                table: "FamilyMembers",
                newName: "LastLoginAttemptAtUtc");

            migrationBuilder.RenameColumn(
                name: "LastGapCheckAt",
                table: "FamilyMembers",
                newName: "LastGapCheckAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "FamilyMembers",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_FamilyMembers_Status_NextSyncAt",
                table: "FamilyMembers",
                newName: "IX_FamilyMembers_Status_NextSyncAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "ApiKeys",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "RolledOverAt",
                table: "ApiKeys",
                newName: "RolledOverAtUtc");

            migrationBuilder.RenameColumn(
                name: "ExpiresAt",
                table: "ApiKeys",
                newName: "ExpiresAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "ApiKeys",
                newName: "CreatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "GlucoseReadings",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "TimestampUtc",
                table: "GlucoseReadings",
                newName: "Timestamp");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "GlucoseReadings",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_GlucoseReadings_FamilyMemberId_TimestampUtc",
                table: "GlucoseReadings",
                newName: "IX_GlucoseReadings_FamilyMemberId_Timestamp");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "FamilyMembers",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "StatusChangedAtUtc",
                table: "FamilyMembers",
                newName: "StatusChangedAt");

            migrationBuilder.RenameColumn(
                name: "NextSyncAtUtc",
                table: "FamilyMembers",
                newName: "NextSyncAt");

            migrationBuilder.RenameColumn(
                name: "LastSyncAtUtc",
                table: "FamilyMembers",
                newName: "LastSyncAt");

            migrationBuilder.RenameColumn(
                name: "LastReadingAtUtc",
                table: "FamilyMembers",
                newName: "LastReadingAt");

            migrationBuilder.RenameColumn(
                name: "LastLoginAttemptAtUtc",
                table: "FamilyMembers",
                newName: "LastLoginAttemptAt");

            migrationBuilder.RenameColumn(
                name: "LastGapCheckAtUtc",
                table: "FamilyMembers",
                newName: "LastGapCheckAt");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "FamilyMembers",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_FamilyMembers_Status_NextSyncAtUtc",
                table: "FamilyMembers",
                newName: "IX_FamilyMembers_Status_NextSyncAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "ApiKeys",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "RolledOverAtUtc",
                table: "ApiKeys",
                newName: "RolledOverAt");

            migrationBuilder.RenameColumn(
                name: "ExpiresAtUtc",
                table: "ApiKeys",
                newName: "ExpiresAt");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "ApiKeys",
                newName: "CreatedAt");
        }
    }
}
