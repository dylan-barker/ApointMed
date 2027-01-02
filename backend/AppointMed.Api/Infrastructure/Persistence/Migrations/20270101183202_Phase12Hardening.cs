using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppointMed.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class Phase12Hardening : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PrivacyRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Resolution = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PrivacyRequests", x => x.Id);
                table.CheckConstraint("ck_privacy_requests_resolution_consistent", "(\"Status\" = 'Received' AND \"ResolvedAtUtc\" IS NULL) OR (\"Status\" IN ('Completed', 'Rejected') AND \"ResolvedAtUtc\" IS NOT NULL)");
                table.CheckConstraint("ck_privacy_requests_status_valid", "\"Status\" IN ('Received', 'Completed', 'Rejected')");
                table.CheckConstraint("ck_privacy_requests_type_valid", "\"Type\" IN ('Access', 'Deletion')");
                table.ForeignKey(
                    name: "FK_PrivacyRequests_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "Permissions",
            columns: new[] { "Id", "CreatedAtUtc", "Description", "Name", "UpdatedAtUtc" },
            values: new object[] { new Guid("b0000000-0000-0000-0000-000000000021"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Review and resolve personal-data access and deletion requests.", "privacy.manage", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

        migrationBuilder.InsertData(
            table: "RolePermissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[] { new Guid("b0000000-0000-0000-0000-000000000021"), new Guid("a0000000-0000-0000-0000-000000000003") });

        migrationBuilder.CreateIndex(
            name: "IX_PrivacyRequests_Status_CreatedAtUtc",
            table: "PrivacyRequests",
            columns: new[] { "Status", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_PrivacyRequests_UserId_CreatedAtUtc",
            table: "PrivacyRequests",
            columns: new[] { "UserId", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_PrivacyRequests_UserId_Type",
            table: "PrivacyRequests",
            columns: new[] { "UserId", "Type" },
            unique: true,
            filter: "\"Status\" = 'Received'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PrivacyRequests");

        migrationBuilder.DeleteData(
            table: "RolePermissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { new Guid("b0000000-0000-0000-0000-000000000021"), new Guid("a0000000-0000-0000-0000-000000000003") });

        migrationBuilder.DeleteData(
            table: "Permissions",
            keyColumn: "Id",
            keyValue: new Guid("b0000000-0000-0000-0000-000000000021"));
    }
}
