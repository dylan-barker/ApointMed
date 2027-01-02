using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace AppointMed.Tests.Integration;

public class SchemaConstraintTests : DatabaseTestBase
{
    private TestGraph _graph = null!;

    public SchemaConstraintTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await using var db = CreateContext();
        _graph = await TestData.CreateGraphAsync(db);
    }

    [Fact]
    public async Task Doctor_RejectsNonPositiveCapacity()
    {
        var exception = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "Doctors" SET "Capacity" = 0 WHERE "Id" = @id""",
            ("id", _graph.DoctorId));

        AssertCheckViolation(exception, "ck_doctors_capacity_positive");
    }

    [Fact]
    public async Task Service_RejectsInvalidDurationAndPrice()
    {
        var durationException = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "Services" SET "DurationMinutes" = 0 WHERE "Id" = @id""",
            ("id", _graph.ServiceId));
        AssertCheckViolation(durationException, "ck_services_duration_positive");

        var priceException = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "Services" SET "Price" = -1 WHERE "Id" = @id""",
            ("id", _graph.ServiceId));
        AssertCheckViolation(priceException, "ck_services_price_non_negative");
    }

    [Fact]
    public async Task Resource_RejectsNonPositiveCapacity()
    {
        var exception = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "Resources" SET "Capacity" = 0 WHERE "Id" = @id""",
            ("id", _graph.ResourceId));

        AssertCheckViolation(exception, "ck_resources_capacity_positive");
    }

    [Fact]
    public async Task WorkingHours_RejectsInvalidTimeRangeAndDayOfWeek()
    {
        Guid workingHoursId;
        await using (var db = CreateContext())
        {
            var workingHours = new WorkingHours
            {
                DoctorId = _graph.DoctorId,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(12, 0),
            };
            db.WorkingHours.Add(workingHours);
            await db.SaveChangesAsync();
            workingHoursId = workingHours.Id;
        }

        var timeException = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "WorkingHours" SET "EndTime" = "StartTime" WHERE "Id" = @id""",
            ("id", workingHoursId));
        AssertCheckViolation(timeException, "ck_working_hours_time_range");

        var dayException = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "WorkingHours" SET "DayOfWeek" = 'Funday' WHERE "Id" = @id""",
            ("id", workingHoursId));
        AssertCheckViolation(dayException, "ck_working_hours_day_of_week");
    }

    [Fact]
    public async Task WorkingHours_UniqueIndexOnlyAppliesToActiveRows()
    {
        Guid firstId;
        await using (var db = CreateContext())
        {
            var first = new WorkingHours
            {
                DoctorId = _graph.DoctorId,
                DayOfWeek = DayOfWeek.Tuesday,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(12, 0),
            };
            db.WorkingHours.Add(first);
            await db.SaveChangesAsync();
            firstId = first.Id;
        }

        await using (var db = CreateContext())
        {
            db.WorkingHours.Add(new WorkingHours
            {
                DoctorId = _graph.DoctorId,
                DayOfWeek = DayOfWeek.Tuesday,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(11, 0),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_WorkingHours_DoctorId_DayOfWeek_StartTime");
        }

        await ExecuteSqlAsync(
            """UPDATE "WorkingHours" SET "IsActive" = false WHERE "Id" = @id""",
            ("id", firstId));

        await using (var db = CreateContext())
        {
            db.WorkingHours.Add(new WorkingHours
            {
                DoctorId = _graph.DoctorId,
                DayOfWeek = DayOfWeek.Tuesday,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(11, 0),
            });
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task ScheduleException_EnforcesAvailabilityShapeAndOneExceptionPerDate()
    {
        await using (var db = CreateContext())
        {
            db.ScheduleExceptions.Add(new ScheduleException
            {
                DoctorId = _graph.DoctorId,
                Date = new DateOnly(2035, 6, 1),
                IsAvailable = true,
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertCheckViolation(
                Assert.IsType<PostgresException>(exception.InnerException),
                "ck_schedule_exceptions_availability_shape");
        }

        await using (var db = CreateContext())
        {
            db.ScheduleExceptions.Add(new ScheduleException
            {
                DoctorId = _graph.DoctorId,
                Date = new DateOnly(2035, 6, 2),
                IsAvailable = false,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(12, 0),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertCheckViolation(
                Assert.IsType<PostgresException>(exception.InnerException),
                "ck_schedule_exceptions_availability_shape");
        }

        var date = new DateOnly(2035, 6, 3);
        await using (var db = CreateContext())
        {
            db.ScheduleExceptions.Add(new ScheduleException
            {
                DoctorId = _graph.DoctorId,
                Date = date,
                IsAvailable = false,
            });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.ScheduleExceptions.Add(new ScheduleException
            {
                DoctorId = _graph.DoctorId,
                Date = date,
                IsAvailable = true,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(12, 0),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_ScheduleExceptions_DoctorId_Date");
        }
    }

    [Fact]
    public async Task BlockedPeriod_RejectsNonPositiveTimeRange()
    {
        var start = new DateTime(2035, 7, 1, 9, 0, 0, DateTimeKind.Utc);
        await using var db = CreateContext();
        db.BlockedPeriods.Add(new BlockedPeriod
        {
            DoctorId = _graph.DoctorId,
            StartDateTimeUtc = start,
            EndDateTimeUtc = start,
            Reason = "Invalid",
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        AssertCheckViolation(Assert.IsType<PostgresException>(exception.InnerException), "ck_blocked_periods_time_range");
    }

    [Fact]
    public async Task BookingPolicy_EnforcesSingletonAndValidValues()
    {
        var positiveException = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "BookingPolicies" SET "SlotIntervalMinutes" = 0 WHERE "Id" = 1""");
        AssertCheckViolation(positiveException, "ck_booking_policies_positive_values");

        var timeZoneException = await ExecuteSqlExpectingErrorAsync(
            """UPDATE "BookingPolicies" SET "ClinicTimeZoneId" = '   ' WHERE "Id" = 1""");
        AssertCheckViolation(timeZoneException, "ck_booking_policies_time_zone_not_blank");

        var singletonException = await ExecuteSqlExpectingErrorAsync(
            """
            INSERT INTO "BookingPolicies"
                ("Id", "ClinicTimeZoneId", "PendingHoldHours", "PendingExpiryBeforeAppointmentMinutes",
                 "PatientCancellationCutoffHours", "MinimumBookingNoticeMinutes", "BookingWindowDays",
                 "SlotIntervalMinutes")
            VALUES (2, 'Africa/Johannesburg', 24, 120, 24, 120, 60, 15)
            """);
        AssertCheckViolation(singletonException, "ck_booking_policies_singleton");
    }

    [Fact]
    public async Task RefreshToken_RejectsExpiryNotAfterCreation()
    {
        Guid userId;
        await using (var db = CreateContext())
        {
            userId = await db.Users.Select(user => user.Id).FirstAsync();
        }

        await using (var db = CreateContext())
        {
            db.RefreshTokens.Add(new RefreshToken
            {
                UserId = userId,
                TokenHash = new string('a', 64),
                FamilyId = Guid.NewGuid(),
                ExpiresAtUtc = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertCheckViolation(
                Assert.IsType<PostgresException>(exception.InnerException),
                "ck_refresh_tokens_expiry_after_creation");
        }
    }

    [Fact]
    public async Task IdempotencyRecord_EnforcesStatusCodeAndKeyUniqueness()
    {
        Guid userId;
        await using (var db = CreateContext())
        {
            userId = await db.Users.Select(user => user.Id).FirstAsync();
        }

        await using (var db = CreateContext())
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                UserId = userId,
                Endpoint = "POST /api/bookings",
                IdempotencyKey = Guid.NewGuid().ToString("N"),
                RequestHash = new string('b', 64),
                ResponseStatusCode = 700,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(1),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertCheckViolation(
                Assert.IsType<PostgresException>(exception.InnerException),
                "ck_idempotency_records_response_status_code");
        }

        var key = Guid.NewGuid().ToString("N");
        await using (var db = CreateContext())
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                UserId = userId,
                Endpoint = "POST /api/bookings",
                IdempotencyKey = key,
                RequestHash = new string('b', 64),
                ResponseStatusCode = 201,
                ResponseBody = "{}",
                ExpiresAtUtc = DateTime.UtcNow.AddDays(1),
            });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                UserId = userId,
                Endpoint = "POST /api/bookings",
                IdempotencyKey = key,
                RequestHash = new string('c', 64),
                ResponseStatusCode = 201,
                ResponseBody = "{}",
                ExpiresAtUtc = DateTime.UtcNow.AddDays(1),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_IdempotencyRecords_UserId_Endpoint_IdempotencyKey");
        }
    }

    [Fact]
    public async Task Customer_UserIdIsUnique()
    {
        Guid userId;
        await using (var db = CreateContext())
        {
            userId = await db.Customers
                .Where(customer => customer.Id == _graph.CustomerId)
                .Select(customer => customer.UserId)
                .SingleAsync();
        }

        await using (var db = CreateContext())
        {
            db.Customers.Add(new Customer { UserId = userId });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Customers_UserId");
        }
    }

    [Fact]
    public async Task Doctor_UserIdAndPracticeNumberAreUnique()
    {
        Guid userId;
        await using (var db = CreateContext())
        {
            userId = await db.Doctors
                .Where(doctor => doctor.Id == _graph.DoctorId)
                .Select(doctor => doctor.UserId)
                .SingleAsync();
        }

        await using (var db = CreateContext())
        {
            db.Doctors.Add(new Doctor { UserId = userId });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Doctors_UserId");
        }

        var practiceException = await ExecuteSqlExpectingErrorAsync(
            """
            UPDATE "Doctors"
            SET "PracticeNumber" = (SELECT "PracticeNumber" FROM "Doctors" WHERE "Id" = @firstId)
            WHERE "Id" = @secondId
            """,
            ("firstId", _graph.DoctorId),
            ("secondId", _graph.SecondDoctorId));
        AssertPostgresError(practiceException, PostgresErrorCodes.UniqueViolation, "IX_Doctors_PracticeNumber");
    }

    [Fact]
    public async Task NamedCatalogs_RejectDuplicateNames()
    {
        var suffix = Guid.NewGuid().ToString("N");

        await using (var db = CreateContext())
        {
            db.Specialties.Add(new Specialty { Name = $"Duplicate specialty {suffix}" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.Specialties.Add(new Specialty { Name = $"Duplicate specialty {suffix}" });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Specialties_Name");
        }

        await using (var db = CreateContext())
        {
            db.Services.Add(new Service
            {
                Name = $"Duplicate service {suffix}",
                DurationMinutes = 15,
                Price = 100m,
            });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.Services.Add(new Service
            {
                Name = $"Duplicate service {suffix}",
                DurationMinutes = 30,
                Price = 200m,
            });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Services_Name");
        }

        await using (var db = CreateContext())
        {
            db.ResourceTypes.Add(new ResourceType { Name = $"Duplicate resource type {suffix}" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.ResourceTypes.Add(new ResourceType { Name = $"Duplicate resource type {suffix}" });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_ResourceTypes_Name");
        }
    }

    [Fact]
    public async Task Resource_NameIsUniqueWithinResourceType()
    {
        var name = $"Resource duplicate {Guid.NewGuid():N}";

        await using (var db = CreateContext())
        {
            db.Resources.Add(new Resource
            {
                ResourceTypeId = _graph.ResourceTypeId,
                Name = name,
                Capacity = 1,
            });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.Resources.Add(new Resource
            {
                ResourceTypeId = _graph.ResourceTypeId,
                Name = name,
                Capacity = 2,
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Resources_ResourceTypeId_Name");
        }
    }

    [Fact]
    public async Task HolidayDateAndPermissionName_AreUnique()
    {
        var date = new DateOnly(2038, 3, 1);
        await using (var db = CreateContext())
        {
            db.Holidays.Add(new Holiday { Date = date, Name = "First" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.Holidays.Add(new Holiday { Date = date, Name = "Second" });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Holidays_Date");
        }

        var permissionName = $"test.permission.{Guid.NewGuid():N}";
        await using (var db = CreateContext())
        {
            db.Permissions.Add(new Permission { Name = permissionName, Description = "First" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            db.Permissions.Add(new Permission { Name = permissionName, Description = "Second" });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertPostgresError(
                Assert.IsType<PostgresException>(exception.InnerException),
                PostgresErrorCodes.UniqueViolation,
                "IX_Permissions_Name");
        }
    }

    [Fact]
    public async Task DeletingRecordsWithBookingHistory_IsRestricted()
    {
        var graph = await CreateFreshGraphAsync();
        var start = new DateTime(2036, 1, 10, 9, 0, 0, DateTimeKind.Utc);

        await using (var db = CreateContext())
        {
            var booking = TestData.CreateBooking(graph, start);
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
        }

        var customerException = await ExecuteSqlExpectingErrorAsync(
            """DELETE FROM "Customers" WHERE "Id" = @id""",
            ("id", graph.CustomerId));
        AssertPostgresError(
            customerException,
            PostgresErrorCodes.RestrictViolation,
            "FK_Bookings_Customers_CustomerId");

        var doctorException = await ExecuteSqlExpectingErrorAsync(
            """DELETE FROM "Doctors" WHERE "Id" = @id""",
            ("id", graph.DoctorId));
        AssertPostgresError(
            doctorException,
            PostgresErrorCodes.RestrictViolation,
            "FK_Bookings_Doctors_DoctorId");

        var standaloneServiceId = Guid.NewGuid();
        await using (var db = CreateContext())
        {
            db.Services.Add(new Service
            {
                Id = standaloneServiceId,
                Name = $"Standalone service {Guid.NewGuid():N}",
                DurationMinutes = 15,
                Price = 100m,
            });
            db.Bookings.Add(new Booking
            {
                CustomerId = graph.CustomerId,
                DoctorId = graph.SecondDoctorId,
                ServiceId = standaloneServiceId,
                StartDateTimeUtc = start.AddHours(2),
                EndDateTimeUtc = start.AddHours(2).AddMinutes(15),
                Status = BookingStatus.Confirmed,
                PriceAtBooking = 100m,
                DoctorCapacityUnit = 1,
            });
            await db.SaveChangesAsync();
        }

        var serviceException = await ExecuteSqlExpectingErrorAsync(
            """DELETE FROM "Services" WHERE "Id" = @id""",
            ("id", standaloneServiceId));
        AssertPostgresError(
            serviceException,
            PostgresErrorCodes.RestrictViolation,
            "FK_Bookings_Services_ServiceId");
    }

    [Fact]
    public async Task DeletingResourceWithReservation_IsRestricted()
    {
        var graph = await CreateFreshGraphAsync();
        var start = new DateTime(2036, 2, 10, 9, 0, 0, DateTimeKind.Utc);

        await using (var db = CreateContext())
        {
            var booking = TestData.CreateBooking(graph, start);
            db.Bookings.Add(booking);
            db.BookingResources.Add(new BookingResource
            {
                BookingId = booking.Id,
                ResourceId = graph.ResourceId,
                CapacityUnit = 1,
                StartDateTimeUtc = start,
                EndDateTimeUtc = start.AddMinutes(30),
            });
            await db.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(
                () => db.Database.ExecuteSqlRawAsync(
                    """DELETE FROM "Resources" WHERE "Id" = {0}""",
                    graph.ResourceId));
            AssertPostgresError(
                exception,
                PostgresErrorCodes.RestrictViolation,
                "FK_BookingResources_Resources_ResourceId");
        }

        await using (var db = CreateContext())
        {
            var exception = await Assert.ThrowsAsync<PostgresException>(
                () => db.Database.ExecuteSqlRawAsync(
                    """DELETE FROM "ResourceTypes" WHERE "Id" = {0}""",
                    graph.ResourceTypeId));
            AssertPostgresError(
                exception,
                PostgresErrorCodes.RestrictViolation,
                "FK_Resources_ResourceTypes_ResourceTypeId");
        }
    }

    [Fact]
    public async Task DeletingUserWithProfile_IsRestricted()
    {
        var graph = await CreateFreshGraphAsync();
        Guid customerUserId;
        Guid doctorUserId;
        await using (var db = CreateContext())
        {
            customerUserId = await db.Customers
                .Where(customer => customer.Id == graph.CustomerId)
                .Select(customer => customer.UserId)
                .SingleAsync();
            doctorUserId = await db.Doctors
                .Where(doctor => doctor.Id == graph.DoctorId)
                .Select(doctor => doctor.UserId)
                .SingleAsync();
        }

        var customerException = await ExecuteSqlExpectingErrorAsync(
            """DELETE FROM "AspNetUsers" WHERE "Id" = @id""",
            ("id", customerUserId));
        AssertPostgresError(
            customerException,
            PostgresErrorCodes.RestrictViolation,
            "FK_Customers_AspNetUsers_UserId");

        var doctorException = await ExecuteSqlExpectingErrorAsync(
            """DELETE FROM "AspNetUsers" WHERE "Id" = @id""",
            ("id", doctorUserId));
        AssertPostgresError(
            doctorException,
            PostgresErrorCodes.RestrictViolation,
            "FK_Doctors_AspNetUsers_UserId");
    }

    [Fact]
    public async Task DeletingBooking_CascadesResourceReservations()
    {
        var graph = await CreateFreshGraphAsync();
        var start = new DateTime(2036, 3, 10, 9, 0, 0, DateTimeKind.Utc);
        Guid bookingId;

        await using (var db = CreateContext())
        {
            var booking = TestData.CreateBooking(graph, start);
            db.Bookings.Add(booking);
            db.BookingResources.Add(new BookingResource
            {
                BookingId = booking.Id,
                ResourceId = graph.ResourceId,
                CapacityUnit = 1,
                StartDateTimeUtc = start,
                EndDateTimeUtc = start.AddMinutes(30),
            });
            await db.SaveChangesAsync();
            bookingId = booking.Id;
        }

        await ExecuteSqlAsync("""DELETE FROM "Bookings" WHERE "Id" = @id""", ("id", bookingId));

        await using (var db = CreateContext())
        {
            Assert.False(await db.BookingResources.AnyAsync(reservation => reservation.BookingId == bookingId));
        }
    }

    [Fact]
    public async Task DeletingDoctorWithoutBookings_CascadesScheduleAndLinkRows()
    {
        var graph = await CreateFreshGraphAsync();
        var start = new DateTime(2036, 4, 10, 9, 0, 0, DateTimeKind.Utc);

        await using (var db = CreateContext())
        {
            db.WorkingHours.Add(new WorkingHours
            {
                DoctorId = graph.DoctorId,
                DayOfWeek = DayOfWeek.Wednesday,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(12, 0),
            });
            db.ScheduleExceptions.Add(new ScheduleException
            {
                DoctorId = graph.DoctorId,
                Date = new DateOnly(2036, 4, 11),
                IsAvailable = false,
            });
            db.BlockedPeriods.Add(new BlockedPeriod
            {
                DoctorId = graph.DoctorId,
                StartDateTimeUtc = start,
                EndDateTimeUtc = start.AddHours(1),
                Reason = "Test",
            });
            await db.SaveChangesAsync();
        }

        await ExecuteSqlAsync("""DELETE FROM "Doctors" WHERE "Id" = @id""", ("id", graph.DoctorId));

        await using (var db = CreateContext())
        {
            Assert.False(await db.WorkingHours.AnyAsync(row => row.DoctorId == graph.DoctorId));
            Assert.False(await db.ScheduleExceptions.AnyAsync(row => row.DoctorId == graph.DoctorId));
            Assert.False(await db.BlockedPeriods.AnyAsync(row => row.DoctorId == graph.DoctorId));
            Assert.False(await db.DoctorServices.AnyAsync(row => row.DoctorId == graph.DoctorId));
            Assert.False(await db.DoctorSpecialties.AnyAsync(row => row.DoctorId == graph.DoctorId));
        }
    }

    [Fact]
    public async Task StaleUpdates_AreRejectedByXminConcurrencyToken()
    {
        await using var firstDb = CreateContext();
        await using var secondDb = CreateContext();

        var firstCopy = await firstDb.Services.SingleAsync(service => service.Id == _graph.ServiceId);
        var secondCopy = await secondDb.Services.SingleAsync(service => service.Id == _graph.ServiceId);

        firstCopy.Price += 10m;
        await firstDb.SaveChangesAsync();

        secondCopy.Price += 20m;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
    }

    [Fact]
    public async Task AuditFields_AreSetOnCreate_AndPreservedOnUpdate()
    {
        var clock = new StubTimeProvider(new DateTimeOffset(2031, 5, 1, 10, 0, 0, TimeSpan.Zero));
        Guid serviceId;

        await using (var db = CreateContext(clock))
        {
            var service = new Service
            {
                Name = $"Audited service {Guid.NewGuid():N}",
                DurationMinutes = 20,
                Price = 100m,
            };
            db.Services.Add(service);
            await db.SaveChangesAsync();
            serviceId = service.Id;
        }

        await using (var db = CreateContext(clock))
        {
            var service = await db.Services.SingleAsync(row => row.Id == serviceId);
            Assert.Equal(clock.GetUtcNow().UtcDateTime, service.CreatedAtUtc);
            Assert.Equal(clock.GetUtcNow().UtcDateTime, service.UpdatedAtUtc);

            clock.Advance(TimeSpan.FromHours(1));
            service.Price = 150m;
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext(clock))
        {
            var service = await db.Services.SingleAsync(row => row.Id == serviceId);
            Assert.Equal(new DateTime(2031, 5, 1, 10, 0, 0, DateTimeKind.Utc), service.CreatedAtUtc);
            Assert.Equal(new DateTime(2031, 5, 1, 11, 0, 0, DateTimeKind.Utc), service.UpdatedAtUtc);
        }
    }

    private async Task<TestGraph> CreateFreshGraphAsync()
    {
        await using var db = CreateContext();
        return await TestData.CreateGraphAsync(db);
    }

    private async Task ExecuteSqlAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private async Task<PostgresException> ExecuteSqlExpectingErrorAsync(
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
    }

    private static void AssertPostgresError(PostgresException exception, string sqlState, string constraintName)
    {
        Assert.Equal(sqlState, exception.SqlState);
        Assert.Equal(constraintName, exception.ConstraintName);
    }

    private static void AssertCheckViolation(PostgresException exception, string constraintName) =>
        AssertPostgresError(exception, PostgresErrorCodes.CheckViolation, constraintName);

    private sealed class StubTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public StubTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
    }
}
