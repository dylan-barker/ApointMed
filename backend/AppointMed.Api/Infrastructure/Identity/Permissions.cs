namespace AppointMed.Api.Infrastructure.Identity;

public static class Permissions
{
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string DoctorsManage = "doctors.manage";
    public const string ServicesManage = "services.manage";
    public const string ResourcesManage = "resources.manage";
    public const string SchedulesManage = "schedules.manage";
    public const string HolidaysManage = "holidays.manage";
    public const string BookingPoliciesManage = "booking-policies.manage";
    public const string ReportsRead = "reports.read";
    public const string BookingsRead = "bookings.read";
    public const string BookingsManage = "bookings.manage";
    public const string CustomersRead = "customers.read";
    public const string CustomersManage = "customers.manage";
    public const string BookingsCreate = "bookings.create";
    public const string BookingsReadOwn = "bookings.read-own";
    public const string BookingsCancelOwn = "bookings.cancel-own";
    public const string BookingsRescheduleOwn = "bookings.reschedule-own";
    public const string BookingsReadAssigned = "bookings.read-assigned";
    public const string BookingsManageAssigned = "bookings.manage-assigned";
    public const string ProfileManageOwn = "profile.manage-own";
    public const string PrivacyManage = "privacy.manage";
}
