using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Availability;
using Xunit;

namespace AppointMed.Tests.Unit;

public class AvailabilityCalculatorTests
{
    private static readonly Guid RequiredTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime DefaultNowUtc = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Monday = new(2027, 1, 4);

    [Fact]
    public void BackToBackBookings_AreAllowed_AndOverlappingBookingsAreBlocked()
    {
        var input = CreateInput(
            Monday,
            Monday,
            workingHours: [Hours(DayOfWeek.Monday, 8, 0, 10, 0)],
            doctorBookings:
            [
                Booking(1, 6, 0, 6, 30, BookingStatus.Confirmed),
            ]);

        var schedule = AvailabilityCalculator.Calculate(input);
        var starts = Starts(schedule, Monday);

        Assert.DoesNotContain(new TimeOnly(8, 0), starts);
        Assert.DoesNotContain(new TimeOnly(8, 15), starts);
        Assert.Contains(new TimeOnly(8, 30), starts);
        Assert.Equal(new TimeOnly(8, 30), starts[0]);
        Assert.Equal(new TimeOnly(9, 30), starts[^1]);
        Assert.Equal(5, starts.Length);
    }

    [Fact]
    public void Breaks_PreventSlotsFromSpanningGaps()
    {
        var input = CreateInput(
            Monday,
            Monday,
            workingHours:
            [
                Hours(DayOfWeek.Monday, 8, 0, 10, 0),
                Hours(DayOfWeek.Monday, 11, 0, 12, 0),
            ]);

        var starts = Starts(AvailabilityCalculator.Calculate(input), Monday);

        Assert.Equal(
            [
                new TimeOnly(8, 0), new TimeOnly(8, 15), new TimeOnly(8, 30), new TimeOnly(8, 45),
                new TimeOnly(9, 0), new TimeOnly(9, 15), new TimeOnly(9, 30),
                new TimeOnly(11, 0), new TimeOnly(11, 15), new TimeOnly(11, 30),
            ],
            starts);
    }

    [Fact]
    public void MidnightLocalDay_ConvertsToThePreviousUtcDay()
    {
        var input = CreateInput(
            Monday,
            Monday,
            workingHours: [Hours(DayOfWeek.Monday, 0, 0, 1, 0)]);

        var schedule = AvailabilityCalculator.Calculate(input);
        var slots = Slots(schedule, Monday);

        Assert.Equal(3, slots.Length);
        Assert.All(slots, slot => Assert.Equal(Monday, slot.LocalDate));
        Assert.Equal(new DateTime(2027, 1, 3, 22, 0, 0, DateTimeKind.Utc), slots[0].StartDateTimeUtc);
        Assert.Equal(new TimeOnly(0, 0), slots[0].LocalStartTime);
        Assert.Equal(new DateTime(2027, 1, 3, 22, 30, 0, DateTimeKind.Utc), slots[^1].StartDateTimeUtc);
        Assert.Equal(new TimeOnly(0, 30), slots[^1].LocalStartTime);
        Assert.Equal(new TimeOnly(1, 0), slots[^1].LocalEndTime);
    }

    [Fact]
    public void DoctorCapacityAboveOne_AllowsOverlappingBookingsUntilAllUnitsAreUsed()
    {
        var workingHours = new[] { Hours(DayOfWeek.Monday, 8, 0, 10, 0) };

        var withOneBooking = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            doctorCapacity: 2,
            doctorBookings: [Booking(1, 6, 0, 6, 30, BookingStatus.Confirmed)]));
        Assert.Contains(new TimeOnly(8, 0), Starts(withOneBooking, Monday));

        var withBothUnits = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            doctorCapacity: 2,
            doctorBookings:
            [
                Booking(1, 6, 0, 6, 30, BookingStatus.Confirmed),
                Booking(2, 6, 0, 6, 30, BookingStatus.Confirmed),
            ]));
        var starts = Starts(withBothUnits, Monday);
        Assert.DoesNotContain(new TimeOnly(8, 0), starts);
        Assert.Contains(new TimeOnly(8, 30), starts);
    }

    [Fact]
    public void ResourceCapacity_IsEnforcedPerResourceAndRequiredType()
    {
        var workingHours = new[] { Hours(DayOfWeek.Monday, 8, 0, 10, 0) };
        var resource = new AvailabilityResource(Guid.NewGuid(), RequiredTypeId, Capacity: 2);
        var requiredTypes = new HashSet<Guid> { RequiredTypeId };

        var oneUnitUsed = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            requiredResourceTypeIds: requiredTypes,
            resources: [resource],
            resourceReservations:
            [
                Reservation(resource.Id, 1, 6, 0, 6, 30, BookingStatus.Confirmed),
            ]));
        Assert.Contains(new TimeOnly(8, 0), Starts(oneUnitUsed, Monday));

        var bothUnitsUsed = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            requiredResourceTypeIds: requiredTypes,
            resources: [resource],
            resourceReservations:
            [
                Reservation(resource.Id, 1, 6, 0, 6, 30, BookingStatus.Confirmed),
                Reservation(resource.Id, 2, 6, 0, 6, 30, BookingStatus.Confirmed),
            ]));
        var starts = Starts(bothUnitsUsed, Monday);
        Assert.DoesNotContain(new TimeOnly(8, 0), starts);
        Assert.Contains(new TimeOnly(8, 30), starts);
    }

    [Fact]
    public void ResourceCapacity_IsSharedAcrossResourcesOfTheSameType()
    {
        var workingHours = new[] { Hours(DayOfWeek.Monday, 8, 0, 10, 0) };
        var firstResource = new AvailabilityResource(Guid.NewGuid(), RequiredTypeId, Capacity: 1);
        var secondResource = new AvailabilityResource(Guid.NewGuid(), RequiredTypeId, Capacity: 1);

        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            requiredResourceTypeIds: new HashSet<Guid> { RequiredTypeId },
            resources: [firstResource, secondResource],
            resourceReservations:
            [
                Reservation(firstResource.Id, 1, 6, 0, 6, 30, BookingStatus.Confirmed),
            ]));

        Assert.Contains(new TimeOnly(8, 0), Starts(schedule, Monday));
    }

    [Fact]
    public void RequiredResourceTypeWithoutResources_MakesTheDayUnavailable()
    {
        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: [Hours(DayOfWeek.Monday, 8, 0, 10, 0)],
            requiredResourceTypeIds: new HashSet<Guid> { RequiredTypeId }));

        Assert.Empty(Slots(schedule, Monday));
    }

    [Fact]
    public void BookingPolicy_MinimumNoticeExcludesSlotsBeforeTheNoticeWindow()
    {
        var nowUtc = new DateTime(2027, 1, 4, 4, 30, 0, DateTimeKind.Utc);

        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: [Hours(DayOfWeek.Monday, 8, 0, 10, 0)],
            nowUtc: nowUtc));

        var starts = Starts(schedule, Monday);
        Assert.DoesNotContain(new TimeOnly(8, 0), starts);
        Assert.Equal(
            [
                new TimeOnly(8, 30), new TimeOnly(8, 45), new TimeOnly(9, 0),
                new TimeOnly(9, 15), new TimeOnly(9, 30),
            ],
            starts);
    }

    [Fact]
    public void BookingPolicy_AdvanceWindowExcludesDatesTooFarAhead()
    {
        var tuesday = Monday.AddDays(1);
        var wednesday = Monday.AddDays(2);
        var policy = DefaultPolicy();
        policy.BookingWindowDays = 2;

        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            tuesday,
            wednesday,
            workingHours:
            [
                Hours(DayOfWeek.Tuesday, 8, 0, 10, 0),
                Hours(DayOfWeek.Wednesday, 8, 0, 10, 0),
            ],
            policy: policy,
            nowUtc: new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc)));

        Assert.NotEmpty(Slots(schedule, tuesday));
        Assert.Empty(Slots(schedule, wednesday));
    }

    [Fact]
    public void ExpiredPendingBookings_DoNotBlockSlots_ButLivePendingAndConfirmedBookingsDo()
    {
        var workingHours = new[] { Hours(DayOfWeek.Monday, 8, 0, 10, 0) };
        var nowUtc = new DateTime(2027, 1, 4, 3, 0, 0, DateTimeKind.Utc);

        var expired = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            nowUtc: nowUtc,
            doctorBookings: [Booking(1, 6, 0, 6, 30, BookingStatus.Pending, nowUtc.AddMinutes(-1))]));
        Assert.Contains(new TimeOnly(8, 0), Starts(expired, Monday));

        var livePending = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            nowUtc: nowUtc,
            doctorBookings: [Booking(1, 6, 0, 6, 30, BookingStatus.Pending, nowUtc.AddMinutes(30))]));
        Assert.DoesNotContain(new TimeOnly(8, 0), Starts(livePending, Monday));

        var confirmed = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            nowUtc: nowUtc,
            doctorBookings: [Booking(1, 6, 0, 6, 30, BookingStatus.Confirmed)]));
        Assert.DoesNotContain(new TimeOnly(8, 0), Starts(confirmed, Monday));

        var cancelled = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            nowUtc: nowUtc,
            doctorBookings: [Booking(1, 6, 0, 6, 30, BookingStatus.Cancelled)]));
        Assert.Contains(new TimeOnly(8, 0), Starts(cancelled, Monday));
    }

    [Fact]
    public void HolidaysAndUnavailableExceptions_CloseTheDay()
    {
        var workingHours = new[] { Hours(DayOfWeek.Monday, 8, 0, 10, 0) };

        var holidaySchedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            holidays: new HashSet<DateOnly> { Monday },
            exceptions:
            [
                new ScheduleException
                {
                    DoctorId = Guid.NewGuid(),
                    Date = Monday,
                    IsAvailable = true,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(10, 0),
                },
            ]));
        Assert.Empty(Slots(holidaySchedule, Monday));

        var unavailableSchedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: workingHours,
            exceptions:
            [
                new ScheduleException
                {
                    DoctorId = Guid.NewGuid(),
                    Date = Monday,
                    IsAvailable = false,
                },
            ]));
        Assert.Empty(Slots(unavailableSchedule, Monday));
    }

    [Fact]
    public void AvailableException_OverridesWorkingHours()
    {
        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: [Hours(DayOfWeek.Monday, 8, 0, 10, 0)],
            exceptions:
            [
                new ScheduleException
                {
                    DoctorId = Guid.NewGuid(),
                    Date = Monday,
                    IsAvailable = true,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(10, 0),
                },
            ]));

        Assert.Equal(
            [new TimeOnly(9, 0), new TimeOnly(9, 15), new TimeOnly(9, 30)],
            Starts(schedule, Monday));
    }

    [Fact]
    public void BlockedPeriods_RemoveOverlappingSlots_AndAllowBackToBackSlots()
    {
        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            Monday,
            Monday,
            workingHours: [Hours(DayOfWeek.Monday, 8, 0, 10, 0)],
            blockedPeriods:
            [
                new BlockedPeriod
                {
                    DoctorId = Guid.NewGuid(),
                    StartDateTimeUtc = new DateTime(2027, 1, 4, 6, 0, 0, DateTimeKind.Utc),
                    EndDateTimeUtc = new DateTime(2027, 1, 4, 6, 45, 0, DateTimeKind.Utc),
                    Reason = "Training",
                    IsActive = true,
                },
            ]));

        var starts = Starts(schedule, Monday);
        Assert.DoesNotContain(new TimeOnly(8, 0), starts);
        Assert.DoesNotContain(new TimeOnly(8, 15), starts);
        Assert.DoesNotContain(new TimeOnly(8, 30), starts);
        Assert.Contains(new TimeOnly(8, 45), starts);
    }

    [Fact]
    public void DaylightSavingTime_SpringForward_SkipsMissingLocalTimeAndUsesCorrectOffsets()
    {
        var sunday = new DateOnly(2027, 3, 14);
        var monday = new DateOnly(2027, 3, 15);
        var policy = DefaultPolicy("America/New_York");

        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            sunday,
            monday,
            workingHours:
            [
                Hours(DayOfWeek.Sunday, 1, 0, 4, 0),
                Hours(DayOfWeek.Monday, 9, 0, 10, 0),
            ],
            policy: policy,
            nowUtc: new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            durationMinutes: 60,
            slotIntervalMinutes: 60));

        var sundaySlots = Slots(schedule, sunday);
        Assert.Equal(
            [new TimeOnly(1, 0), new TimeOnly(3, 0)],
            sundaySlots.Select(slot => slot.LocalStartTime).ToArray());
        Assert.Equal(
            [
                new DateTime(2027, 3, 14, 6, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 3, 14, 7, 0, 0, DateTimeKind.Utc),
            ],
            sundaySlots.Select(slot => slot.StartDateTimeUtc).ToArray());
        Assert.Equal(new TimeOnly(3, 0), sundaySlots[0].LocalEndTime);

        var mondaySlot = Assert.Single(Slots(schedule, monday));
        Assert.Equal(new DateTime(2027, 3, 15, 13, 0, 0, DateTimeKind.Utc), mondaySlot.StartDateTimeUtc);
    }

    [Fact]
    public void DaylightSavingTime_FallBack_ProducesOrderedUniqueUtcStarts()
    {
        var sunday = new DateOnly(2027, 11, 7);
        var policy = DefaultPolicy("America/New_York");

        var schedule = AvailabilityCalculator.Calculate(CreateInput(
            sunday,
            sunday,
            workingHours: [Hours(DayOfWeek.Sunday, 1, 0, 3, 0)],
            policy: policy,
            nowUtc: new DateTime(2027, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            durationMinutes: 60,
            slotIntervalMinutes: 60));

        var slots = Slots(schedule, sunday);
        Assert.Equal(2, slots.Length);
        Assert.True(slots[0].StartDateTimeUtc < slots[1].StartDateTimeUtc);
        Assert.Equal(new DateTime(2027, 11, 7, 6, 0, 0, DateTimeKind.Utc), slots[0].StartDateTimeUtc);
        Assert.Equal(new DateTime(2027, 11, 7, 7, 0, 0, DateTimeKind.Utc), slots[1].StartDateTimeUtc);
    }

    private static AvailabilityInput CreateInput(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<WorkingHours>? workingHours = null,
        IReadOnlyList<ScheduleException>? exceptions = null,
        IReadOnlySet<DateOnly>? holidays = null,
        IReadOnlyList<BlockedPeriod>? blockedPeriods = null,
        IReadOnlyList<DoctorBookingOccupancy>? doctorBookings = null,
        IReadOnlyList<ResourceOccupancy>? resourceReservations = null,
        IReadOnlyList<AvailabilityResource>? resources = null,
        IReadOnlySet<Guid>? requiredResourceTypeIds = null,
        BookingPolicy? policy = null,
        DateTime? nowUtc = null,
        int doctorCapacity = 1,
        int durationMinutes = 30,
        int slotIntervalMinutes = 15)
    {
        var effectivePolicy = policy ?? DefaultPolicy();
        effectivePolicy.SlotIntervalMinutes = slotIntervalMinutes;
        return new AvailabilityInput(
            Guid.NewGuid(),
            doctorCapacity,
            durationMinutes,
            requiredResourceTypeIds ?? new HashSet<Guid>(),
            from,
            to,
            nowUtc ?? DefaultNowUtc,
            effectivePolicy,
            workingHours ?? [],
            exceptions ?? [],
            holidays ?? new HashSet<DateOnly>(),
            blockedPeriods ?? [],
            doctorBookings ?? [],
            resourceReservations ?? [],
            resources ?? []);
    }

    private static BookingPolicy DefaultPolicy(
        string timeZoneId = "Africa/Johannesburg",
        int minimumNoticeMinutes = 120,
        int bookingWindowDays = 60,
        int slotIntervalMinutes = 15) =>
        new()
        {
            ClinicTimeZoneId = timeZoneId,
            MinimumBookingNoticeMinutes = minimumNoticeMinutes,
            BookingWindowDays = bookingWindowDays,
            SlotIntervalMinutes = slotIntervalMinutes,
        };

    private static WorkingHours Hours(
        DayOfWeek dayOfWeek,
        int startHour,
        int startMinute,
        int endHour,
        int endMinute) =>
        new()
        {
            DoctorId = Guid.NewGuid(),
            DayOfWeek = dayOfWeek,
            StartTime = new TimeOnly(startHour, startMinute),
            EndTime = new TimeOnly(endHour, endMinute),
            IsActive = true,
        };

    private static DoctorBookingOccupancy Booking(
        int doctorCapacityUnit,
        int startHourUtc,
        int startMinuteUtc,
        int endHourUtc,
        int endMinuteUtc,
        BookingStatus status,
        DateTime? pendingExpiresAtUtc = null) =>
        new(
            Guid.NewGuid(),
            doctorCapacityUnit,
            new DateTime(2027, 1, 4, startHourUtc, startMinuteUtc, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 4, endHourUtc, endMinuteUtc, 0, DateTimeKind.Utc),
            status,
            pendingExpiresAtUtc);

    private static ResourceOccupancy Reservation(
        Guid resourceId,
        int capacityUnit,
        int startHourUtc,
        int startMinuteUtc,
        int endHourUtc,
        int endMinuteUtc,
        BookingStatus status) =>
        new(
            Guid.NewGuid(),
            resourceId,
            capacityUnit,
            new DateTime(2027, 1, 4, startHourUtc, startMinuteUtc, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 4, endHourUtc, endMinuteUtc, 0, DateTimeKind.Utc),
            status,
            null);

    private static AvailabilitySlot[] Slots(AvailabilitySchedule schedule, DateOnly date) =>
        schedule.Days.Single(day => day.Date == date).Slots.ToArray();

    private static TimeOnly[] Starts(AvailabilitySchedule schedule, DateOnly date) =>
        Slots(schedule, date).Select(slot => slot.LocalStartTime).ToArray();
}
