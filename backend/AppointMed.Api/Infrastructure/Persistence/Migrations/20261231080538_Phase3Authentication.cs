using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppointMed.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Phase3Authentication : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "LastLoginAtUtc",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PrivacyConsentAtUtc",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PrivacyConsentVersion",
            table: "AspNetUsers",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LastLoginAtUtc",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PrivacyConsentAtUtc",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PrivacyConsentVersion",
            table: "AspNetUsers");
    }
}
