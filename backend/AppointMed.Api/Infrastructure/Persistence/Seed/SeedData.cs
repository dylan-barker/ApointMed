using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Infrastructure.Persistence.Seed;

public static class SeedData
{
    public static readonly DateTime SeededAtUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly Guid PatientRoleId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid DoctorRoleId = Guid.Parse("a0000000-0000-0000-0000-000000000002");
    public static readonly Guid AdministratorRoleId = Guid.Parse("a0000000-0000-0000-0000-000000000003");

    private static readonly (Guid Id, string Name, string Description, Role[] Roles)[] PermissionDefinitions =
    [
        (PermissionId(1), Permissions.UsersManage, "Create, update, deactivate and inspect user accounts.", [Role.Administrator]),
        (PermissionId(2), Permissions.RolesManage, "Manage roles and role permissions.", [Role.Administrator]),
        (PermissionId(3), Permissions.DoctorsManage, "Create, update and deactivate doctors.", [Role.Administrator]),
        (PermissionId(4), Permissions.ServicesManage, "Create, update and deactivate services.", [Role.Administrator]),
        (PermissionId(5), Permissions.ResourcesManage, "Manage resource types and resources.", [Role.Administrator]),
        (PermissionId(6), Permissions.SchedulesManage, "Manage working hours, exceptions and blocked periods.", [Role.Administrator]),
        (PermissionId(7), Permissions.HolidaysManage, "Manage clinic holidays.", [Role.Administrator]),
        (PermissionId(8), Permissions.BookingPoliciesManage, "Manage booking policy settings.", [Role.Administrator]),
        (PermissionId(9), Permissions.ReportsRead, "View operational reports.", [Role.Administrator]),
        (PermissionId(10), Permissions.BookingsRead, "Read bookings for any patient or doctor.", [Role.Administrator]),
        (PermissionId(11), Permissions.BookingsManage, "Confirm, cancel, complete and mark no-show for any booking.", [Role.Administrator]),
        (PermissionId(12), Permissions.CustomersRead, "Read customer profiles.", [Role.Administrator, Role.Doctor]),
        (PermissionId(13), Permissions.CustomersManage, "Update customer profiles.", [Role.Administrator]),
        (PermissionId(14), Permissions.BookingsCreate, "Create bookings.", [Role.Administrator, Role.Patient]),
        (PermissionId(15), Permissions.BookingsReadOwn, "Read the signed-in patient's bookings.", [Role.Patient]),
        (PermissionId(16), Permissions.BookingsCancelOwn, "Cancel the signed-in patient's bookings.", [Role.Patient]),
        (PermissionId(17), Permissions.BookingsRescheduleOwn, "Reschedule the signed-in patient's bookings.", [Role.Patient]),
        (PermissionId(18), Permissions.BookingsReadAssigned, "Read bookings assigned to the signed-in doctor.", [Role.Doctor]),
        (PermissionId(19), Permissions.BookingsManageAssigned, "Confirm, complete and mark no-show for assigned bookings.", [Role.Doctor]),
        (PermissionId(20), Permissions.ProfileManageOwn, "Update the signed-in user's own profile.", [Role.Patient, Role.Doctor]),
        (PermissionId(21), Permissions.PrivacyManage, "Review and resolve personal-data access and deletion requests.", [Role.Administrator]),
    ];

    public static readonly ApplicationRole[] Roles =
    [
        CreateRole(PatientRoleId, Role.Patient, "1"),
        CreateRole(DoctorRoleId, Role.Doctor, "2"),
        CreateRole(AdministratorRoleId, Role.Administrator, "3"),
    ];

    public static readonly Permission[] PermissionSeeds = PermissionDefinitions
        .Select(definition => new Permission
        {
            Id = definition.Id,
            Name = definition.Name,
            Description = definition.Description,
            CreatedAtUtc = SeededAtUtc,
            UpdatedAtUtc = SeededAtUtc,
        })
        .ToArray();

    public static readonly RolePermission[] RolePermissions = PermissionDefinitions
        .SelectMany(definition => definition.Roles.Select(role => new RolePermission
        {
            RoleId = RoleId(role),
            PermissionId = definition.Id,
        }))
        .ToArray();

    public static Guid RoleId(Role role) => role switch
    {
        Role.Patient => PatientRoleId,
        Role.Doctor => DoctorRoleId,
        Role.Administrator => AdministratorRoleId,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role."),
    };

    private static Guid PermissionId(int ordinal) =>
        Guid.Parse($"b0000000-0000-0000-0000-{ordinal:D12}");

    private static ApplicationRole CreateRole(Guid id, Role role, string concurrencyStamp) => new()
    {
        Id = id,
        Name = role.ToString(),
        NormalizedName = role.ToString().ToUpperInvariant(),
        ConcurrencyStamp = concurrencyStamp,
    };
}
