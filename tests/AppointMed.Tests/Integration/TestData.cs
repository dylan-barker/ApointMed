using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;

namespace AppointMed.Tests.Integration;

internal sealed class TestGraph
{
    public required Guid CustomerId { get; init; }

    public required Guid SecondCustomerId { get; init; }

    public required Guid DoctorId { get; init; }

    public required Guid SecondDoctorId { get; init; }

    public required Guid ServiceId { get; init; }

    public required Guid ResourceTypeId { get; init; }

    public required Guid ResourceId { get; init; }
}

internal static class TestData
{
    public static async Task<TestGraph> CreateGraphAsync(
        AppDbContext db,
        int doctorCapacity = 1,
        int resourceCapacity = 1)
    {
        var suffix = Guid.NewGuid().ToString("N");

        var customerUser = CreateUser($"customer-{suffix}@test.local", "Customer", "One");
        var secondCustomerUser = CreateUser($"customer2-{suffix}@test.local", "Customer", "Two");
        var doctorUser = CreateUser($"doctor-{suffix}@test.local", "Doctor", "One");
        var secondDoctorUser = CreateUser($"doctor2-{suffix}@test.local", "Doctor", "Two");

        var customer = new Customer { UserId = customerUser.Id, User = customerUser };
        var secondCustomer = new Customer { UserId = secondCustomerUser.Id, User = secondCustomerUser };

        var doctor = new Doctor
        {
            UserId = doctorUser.Id,
            User = doctorUser,
            Capacity = doctorCapacity,
            PracticeNumber = $"A{suffix[..10]}",
        };
        var secondDoctor = new Doctor
        {
            UserId = secondDoctorUser.Id,
            User = secondDoctorUser,
            Capacity = doctorCapacity,
            PracticeNumber = $"B{suffix[..10]}",
        };

        var specialty = new Specialty { Name = $"Specialty {suffix}" };
        var resourceType = new ResourceType { Name = $"Resource type {suffix}" };
        var resource = new Resource
        {
            ResourceTypeId = resourceType.Id,
            ResourceType = resourceType,
            Name = $"Resource {suffix}",
            Capacity = resourceCapacity,
        };
        var service = new Service
        {
            Name = $"Service {suffix}",
            DurationMinutes = 30,
            Price = 500m,
        };
        service.RequiredResourceTypes.Add(new ServiceResourceType
        {
            ServiceId = service.Id,
            ResourceTypeId = resourceType.Id,
        });
        doctor.Services.Add(new DoctorService { DoctorId = doctor.Id, ServiceId = service.Id });
        doctor.Specialties.Add(new DoctorSpecialty { DoctorId = doctor.Id, SpecialtyId = specialty.Id });

        db.Users.AddRange(customerUser, secondCustomerUser, doctorUser, secondDoctorUser);
        db.Customers.AddRange(customer, secondCustomer);
        db.Doctors.AddRange(doctor, secondDoctor);
        db.Specialties.Add(specialty);
        db.ResourceTypes.Add(resourceType);
        db.Resources.Add(resource);
        db.Services.Add(service);
        await db.SaveChangesAsync();

        return new TestGraph
        {
            CustomerId = customer.Id,
            SecondCustomerId = secondCustomer.Id,
            DoctorId = doctor.Id,
            SecondDoctorId = secondDoctor.Id,
            ServiceId = service.Id,
            ResourceTypeId = resourceType.Id,
            ResourceId = resource.Id,
        };
    }

    public static Booking CreateBooking(
        TestGraph graph,
        DateTime startUtc,
        BookingStatus status = BookingStatus.Pending,
        int doctorCapacityUnit = 1,
        Guid? customerId = null,
        Guid? doctorId = null,
        int durationMinutes = 30)
    {
        var booking = new Booking
        {
            CustomerId = customerId ?? graph.CustomerId,
            DoctorId = doctorId ?? graph.DoctorId,
            ServiceId = graph.ServiceId,
            StartDateTimeUtc = startUtc,
            EndDateTimeUtc = startUtc.AddMinutes(durationMinutes),
            Status = status,
            PriceAtBooking = 500m,
            DoctorCapacityUnit = doctorCapacityUnit,
        };

        if (status == BookingStatus.Pending)
        {
            booking.PendingExpiresAtUtc = startUtc.AddHours(-2);
        }

        if (status == BookingStatus.Cancelled)
        {
            booking.CancellationReason = CancellationReason.PatientRequest;
            booking.CancelledAtUtc = DateTime.UtcNow;
        }

        return booking;
    }

    public static async Task<Guid> CreateCustomerAsync(AppDbContext db, string prefix)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var user = CreateUser(
            $"{prefix}-{suffix}@test.local",
            "Extra",
            "Customer");
        var customer = new Customer { UserId = user.Id, User = user };
        db.Users.Add(user);
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer.Id;
    }

    private static ApplicationUser CreateUser(string email, string firstName, string lastName) => new()
    {
        Id = Guid.NewGuid(),
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        EmailConfirmed = true,
        FirstName = firstName,
        LastName = lastName,
        IsActive = true,
        SecurityStamp = Guid.NewGuid().ToString(),
        ConcurrencyStamp = Guid.NewGuid().ToString(),
    };
}
