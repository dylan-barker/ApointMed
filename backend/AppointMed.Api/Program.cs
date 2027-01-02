using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Configuration;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Logging;
using AppointMed.Api.Common.Middleware;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Administration.BookingPolicies.GetBookingPolicy;
using AppointMed.Api.Features.Administration.BookingPolicies.UpdateBookingPolicy;
using AppointMed.Api.Features.Administration.PermissionCatalog.ListPermissions;
using AppointMed.Api.Features.Administration.Reports.GetReport;
using AppointMed.Api.Features.Administration.Roles.ListRoles;
using AppointMed.Api.Features.Administration.Roles.UpdateRolePermissions;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Features.Administration.Users.CreateUser;
using AppointMed.Api.Features.Administration.Users.GetUser;
using AppointMed.Api.Features.Administration.Users.ListUsers;
using AppointMed.Api.Features.Administration.Users.UpdateUser;
using AppointMed.Api.Features.Authentication.ForgotPassword;
using AppointMed.Api.Features.Authentication.GetCurrentUser;
using AppointMed.Api.Features.Authentication.Login;
using AppointMed.Api.Features.Authentication.Logout;
using AppointMed.Api.Features.Authentication.RefreshToken;
using AppointMed.Api.Features.Authentication.Register;
using AppointMed.Api.Features.Authentication.ResetPassword;
using AppointMed.Api.Features.Availability.BlockedPeriods.CreateBlockedPeriod;
using AppointMed.Api.Features.Availability.BlockedPeriods.DeactivateBlockedPeriod;
using AppointMed.Api.Features.Availability.BlockedPeriods.ListBlockedPeriods;
using AppointMed.Api.Features.Availability.BlockedPeriods.UpdateBlockedPeriod;
using AppointMed.Api.Features.Availability.GetAvailableDates;
using AppointMed.Api.Features.Availability.GetAvailableSlots;
using AppointMed.Api.Features.Availability.Holidays.CreateHoliday;
using AppointMed.Api.Features.Availability.Holidays.DeactivateHoliday;
using AppointMed.Api.Features.Availability.Holidays.ListHolidays;
using AppointMed.Api.Features.Availability.Holidays.UpdateHoliday;
using AppointMed.Api.Features.Availability.ScheduleExceptions.CreateScheduleException;
using AppointMed.Api.Features.Availability.ScheduleExceptions.DeleteScheduleException;
using AppointMed.Api.Features.Availability.ScheduleExceptions.ListScheduleExceptions;
using AppointMed.Api.Features.Availability.ScheduleExceptions.UpdateScheduleException;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Features.Availability.WorkingHours.CreateWorkingHours;
using AppointMed.Api.Features.Availability.WorkingHours.DeactivateWorkingHours;
using AppointMed.Api.Features.Availability.WorkingHours.ListWorkingHours;
using AppointMed.Api.Features.Availability.WorkingHours.UpdateWorkingHours;
using AppointMed.Api.Features.Bookings.CancelBooking;
using AppointMed.Api.Features.Bookings.CompleteBooking;
using AppointMed.Api.Features.Bookings.ConfirmBooking;
using AppointMed.Api.Features.Bookings.CreateBooking;
using AppointMed.Api.Features.Bookings.ExpirePendingBookings;
using AppointMed.Api.Features.Bookings.GetBookingById;
using AppointMed.Api.Features.Bookings.GetBookings;
using AppointMed.Api.Features.Bookings.MarkNoShow;
using AppointMed.Api.Features.Bookings.Shared;
using AppointMed.Api.Features.Bookings.UpdateBooking;
using AppointMed.Api.Features.Clinic.GetClinicTimeZone;
using AppointMed.Api.Features.Customers.CreateCustomer;
using AppointMed.Api.Features.Customers.GetCustomer;
using AppointMed.Api.Features.Customers.GetMyCustomerProfile;
using AppointMed.Api.Features.Customers.SearchCustomers;
using AppointMed.Api.Features.Customers.Shared;
using AppointMed.Api.Features.Customers.UpdateCustomer;
using AppointMed.Api.Features.Doctors.CreateDoctor;
using AppointMed.Api.Features.Doctors.GetDoctor;
using AppointMed.Api.Features.Doctors.SearchDoctors;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Features.Doctors.Specialties.CreateSpecialty;
using AppointMed.Api.Features.Doctors.Specialties.ListSpecialties;
using AppointMed.Api.Features.Doctors.Specialties.UpdateSpecialty;
using AppointMed.Api.Features.Doctors.UpdateDoctor;
using AppointMed.Api.Features.Privacy.ExportPersonalData;
using AppointMed.Api.Features.Privacy.ListMyPrivacyRequests;
using AppointMed.Api.Features.Privacy.ListPrivacyRequests;
using AppointMed.Api.Features.Privacy.ResolvePrivacyRequest;
using AppointMed.Api.Features.Privacy.Retention;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Features.Privacy.SubmitPrivacyRequest;
using AppointMed.Api.Features.Resources.Resources.CreateResource;
using AppointMed.Api.Features.Resources.Resources.GetResource;
using AppointMed.Api.Features.Resources.Resources.SearchResources;
using AppointMed.Api.Features.Resources.Resources.UpdateResource;
using AppointMed.Api.Features.Resources.ResourceTypes.CreateResourceType;
using AppointMed.Api.Features.Resources.ResourceTypes.ListResourceTypes;
using AppointMed.Api.Features.Resources.ResourceTypes.UpdateResourceType;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Features.Samples.GetGreeting;
using AppointMed.Api.Features.Services.CreateService;
using AppointMed.Api.Features.Services.DeactivateService;
using AppointMed.Api.Features.Services.GetService;
using AppointMed.Api.Features.Services.SearchServices;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Features.Services.UpdateService;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Authentication;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Notifications;
using AppointMed.Api.Infrastructure.Observability;
using AppointMed.Api.Infrastructure.Persistence;
using AppointMed.Api.Infrastructure.Persistence.Seed;
using AppointMed.Api.Infrastructure.Privacy;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1024 * 1024);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Destructure.With(new RedactingDestructuringPolicy())
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] {SourceContext} {Message:lj}{NewLine}{Exception}"));

builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));
builder.Services.Configure<RateLimitingOptions>(builder.Configuration.GetSection(RateLimitingOptions.SectionName));
builder.Services.Configure<AuthRateLimitingOptions>(
    builder.Configuration.GetSection(AuthRateLimitingOptions.SectionName));
builder.Services.Configure<PrivacyOptions>(builder.Configuration.GetSection(PrivacyOptions.SectionName));
builder.Services.Configure<HstsOptions>(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);
builder.Services.AddEndpoints(typeof(Program).Assembly);
builder.Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Scoped);
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddAuthenticationServices(builder.Configuration);
builder.Services.AddNotifications(builder.Configuration);
builder.Services.AddObservability(builder.Configuration);
builder.Services.AddAvailability();
builder.Services.AddScoped<BookingTransactionRunner>();
builder.Services.AddScoped<BookingLocks>();
builder.Services.AddScoped<IBookingReservationService, BookingReservationService>();
builder.Services.AddScoped<IBookingExpiryService, BookingExpiryService>();
builder.Services.AddScoped<IDataRetentionService, DataRetentionService>();
builder.Services.Configure<InitialAdminOptions>(
    builder.Configuration.GetSection(InitialAdminOptions.SectionName));

builder.Services.AddScoped<IRequestHandler<GetGreetingRequest, Result<GetGreetingResponse>>, GetGreetingHandler>();
builder.Services.AddScoped<IRequestHandler<RegisterRequest, Result<AuthResponse>>, RegisterHandler>();
builder.Services.AddScoped<IRequestHandler<LoginRequest, Result<AuthResponse>>, LoginHandler>();
builder.Services.AddScoped<IRequestHandler<RefreshTokenRequest, Result<AuthResponse>>, RefreshTokenHandler>();
builder.Services.AddScoped<IRequestHandler<LogoutRequest, Result>, LogoutHandler>();
builder.Services.AddScoped<IRequestHandler<ForgotPasswordRequest, Result>, ForgotPasswordHandler>();
builder.Services.AddScoped<IRequestHandler<ResetPasswordRequest, Result>, ResetPasswordHandler>();
builder.Services.AddScoped<IRequestHandler<GetCurrentUserRequest, Result<CurrentUserResponse>>, GetCurrentUserHandler>();
builder.Services.AddScoped<AuditTrail>();
builder.Services.AddScoped<IRequestHandler<CreateCustomerRequest, Result<CustomerProfileResponse>>, CreateCustomerHandler>();
builder.Services.AddScoped<IRequestHandler<GetCustomerRequest, Result<CustomerProfileResponse>>, GetCustomerHandler>();
builder.Services.AddScoped<IRequestHandler<GetMyCustomerProfileRequest, Result<CustomerProfileResponse>>, GetMyCustomerProfileHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateCustomerRequest, Result<CustomerProfileResponse>>, UpdateCustomerHandler>();
builder.Services.AddScoped<IRequestHandler<SearchCustomersRequest, Result<PagedResult<CustomerSummaryResponse>>>, SearchCustomersHandler>();
builder.Services.AddScoped<IRequestHandler<CreateDoctorRequest, Result<DoctorProfileResponse>>, CreateDoctorHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateDoctorRequest, Result<DoctorProfileResponse>>, UpdateDoctorHandler>();
builder.Services.AddScoped<IRequestHandler<GetDoctorRequest, Result<DoctorProfileResponse>>, GetDoctorHandler>();
builder.Services.AddScoped<IRequestHandler<SearchDoctorsRequest, Result<PagedResult<DoctorSummaryResponse>>>, SearchDoctorsHandler>();
builder.Services.AddScoped<IRequestHandler<CreateSpecialtyRequest, Result<SpecialtyResponse>>, CreateSpecialtyHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateSpecialtyRequest, Result<SpecialtyResponse>>, UpdateSpecialtyHandler>();
builder.Services.AddScoped<IRequestHandler<ListSpecialtiesRequest, Result<PagedResult<SpecialtyResponse>>>, ListSpecialtiesHandler>();
builder.Services.AddScoped<IRequestHandler<CreateServiceRequest, Result<ServiceResponse>>, CreateServiceHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateServiceRequest, Result<ServiceResponse>>, UpdateServiceHandler>();
builder.Services.AddScoped<IRequestHandler<DeactivateServiceRequest, Result<ServiceResponse>>, DeactivateServiceHandler>();
builder.Services.AddScoped<IRequestHandler<GetServiceRequest, Result<ServiceResponse>>, GetServiceHandler>();
builder.Services.AddScoped<IRequestHandler<SearchServicesRequest, Result<PagedResult<ServiceSummaryResponse>>>, SearchServicesHandler>();
builder.Services.AddScoped<IRequestHandler<CreateResourceTypeRequest, Result<ResourceTypeResponse>>, CreateResourceTypeHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateResourceTypeRequest, Result<ResourceTypeResponse>>, UpdateResourceTypeHandler>();
builder.Services.AddScoped<IRequestHandler<ListResourceTypesRequest, Result<PagedResult<ResourceTypeResponse>>>, ListResourceTypesHandler>();
builder.Services.AddScoped<IRequestHandler<CreateResourceRequest, Result<ResourceResponse>>, CreateResourceHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateResourceRequest, Result<ResourceResponse>>, UpdateResourceHandler>();
builder.Services.AddScoped<IRequestHandler<GetResourceRequest, Result<ResourceResponse>>, GetResourceHandler>();
builder.Services.AddScoped<IRequestHandler<SearchResourcesRequest, Result<PagedResult<ResourceSummaryResponse>>>, SearchResourcesHandler>();
builder.Services.AddScoped<IRequestHandler<GetAvailableSlotsRequest, Result<AvailableSlotsResponse>>, GetAvailableSlotsHandler>();
builder.Services.AddScoped<IRequestHandler<GetAvailableDatesRequest, Result<AvailableDatesResponse>>, GetAvailableDatesHandler>();
builder.Services.AddScoped<IRequestHandler<ListWorkingHoursRequest, Result<IReadOnlyList<WorkingHoursResponse>>>, ListWorkingHoursHandler>();
builder.Services.AddScoped<IRequestHandler<CreateWorkingHoursRequest, Result<WorkingHoursResponse>>, CreateWorkingHoursHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateWorkingHoursRequest, Result<WorkingHoursResponse>>, UpdateWorkingHoursHandler>();
builder.Services.AddScoped<IRequestHandler<DeactivateWorkingHoursRequest, Result>, DeactivateWorkingHoursHandler>();
builder.Services.AddScoped<IRequestHandler<ListHolidaysRequest, Result<IReadOnlyList<HolidayResponse>>>, ListHolidaysHandler>();
builder.Services.AddScoped<IRequestHandler<CreateHolidayRequest, Result<HolidayResponse>>, CreateHolidayHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateHolidayRequest, Result<HolidayResponse>>, UpdateHolidayHandler>();
builder.Services.AddScoped<IRequestHandler<DeactivateHolidayRequest, Result>, DeactivateHolidayHandler>();
builder.Services.AddScoped<IRequestHandler<ListScheduleExceptionsRequest, Result<IReadOnlyList<ScheduleExceptionResponse>>>, ListScheduleExceptionsHandler>();
builder.Services.AddScoped<IRequestHandler<CreateScheduleExceptionRequest, Result<ScheduleExceptionResponse>>, CreateScheduleExceptionHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateScheduleExceptionRequest, Result<ScheduleExceptionResponse>>, UpdateScheduleExceptionHandler>();
builder.Services.AddScoped<IRequestHandler<DeleteScheduleExceptionRequest, Result>, DeleteScheduleExceptionHandler>();
builder.Services.AddScoped<IRequestHandler<ListBlockedPeriodsRequest, Result<IReadOnlyList<BlockedPeriodResponse>>>, ListBlockedPeriodsHandler>();
builder.Services.AddScoped<IRequestHandler<CreateBlockedPeriodRequest, Result<BlockedPeriodResponse>>, CreateBlockedPeriodHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateBlockedPeriodRequest, Result<BlockedPeriodResponse>>, UpdateBlockedPeriodHandler>();
builder.Services.AddScoped<IRequestHandler<DeactivateBlockedPeriodRequest, Result>, DeactivateBlockedPeriodHandler>();
builder.Services.AddScoped<IRequestHandler<CreateBookingRequest, Result<BookingResponse>>, CreateBookingHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateBookingRequest, Result<BookingResponse>>, UpdateBookingHandler>();
builder.Services.AddScoped<IRequestHandler<CancelBookingRequest, Result<BookingResponse>>, CancelBookingHandler>();
builder.Services.AddScoped<IRequestHandler<ConfirmBookingRequest, Result<BookingResponse>>, ConfirmBookingHandler>();
builder.Services.AddScoped<IRequestHandler<CompleteBookingRequest, Result<BookingResponse>>, CompleteBookingHandler>();
builder.Services.AddScoped<IRequestHandler<MarkNoShowRequest, Result<BookingResponse>>, MarkNoShowHandler>();
builder.Services.AddScoped<IRequestHandler<GetBookingByIdRequest, Result<BookingResponse>>, GetBookingByIdHandler>();
builder.Services.AddScoped<IRequestHandler<GetBookingsRequest, Result<PagedResult<BookingResponse>>>, GetBookingsHandler>();
builder.Services.AddScoped<IRequestHandler<ListUsersRequest, Result<PagedResult<UserResponse>>>, ListUsersHandler>();
builder.Services.AddScoped<IRequestHandler<GetUserRequest, Result<UserResponse>>, GetUserHandler>();
builder.Services.AddScoped<IRequestHandler<CreateUserRequest, Result<UserResponse>>, CreateUserHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateUserRequest, Result<UserResponse>>, UpdateUserHandler>();
builder.Services.AddScoped<IRequestHandler<ListRolesRequest, Result<IReadOnlyList<RoleResponse>>>, ListRolesHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateRolePermissionsRequest, Result<RoleResponse>>, UpdateRolePermissionsHandler>();
builder.Services.AddScoped<IRequestHandler<ListPermissionsRequest, Result<IReadOnlyList<PermissionResponse>>>, ListPermissionsHandler>();
builder.Services.AddScoped<IRequestHandler<GetBookingPolicyRequest, Result<BookingPolicyResponse>>, GetBookingPolicyHandler>();
builder.Services.AddScoped<IRequestHandler<UpdateBookingPolicyRequest, Result<BookingPolicyResponse>>, UpdateBookingPolicyHandler>();
builder.Services.AddScoped<IRequestHandler<GetReportRequest, Result<ReportResponse>>, GetReportHandler>();
builder.Services.AddScoped<IRequestHandler<GetClinicTimeZoneRequest, Result<ClinicTimeZoneResponse>>, GetClinicTimeZoneHandler>();
builder.Services.AddScoped<IRequestHandler<ExportPersonalDataRequest, Result<PersonalDataExportResponse>>, ExportPersonalDataHandler>();
builder.Services.AddScoped<IRequestHandler<SubmitPrivacyRequestRequest, Result<PrivacyRequestResponse>>, SubmitPrivacyRequestHandler>();
builder.Services.AddScoped<IRequestHandler<ListMyPrivacyRequestsRequest, Result<IReadOnlyList<PrivacyRequestResponse>>>, ListMyPrivacyRequestsHandler>();
builder.Services.AddScoped<IRequestHandler<ListPrivacyRequestsRequest, Result<PagedResult<AdminPrivacyRequestResponse>>>, ListPrivacyRequestsHandler>();
builder.Services.AddScoped<IRequestHandler<ResolvePrivacyRequestRequest, Result<AdminPrivacyRequestResponse>>, ResolvePrivacyRequestHandler>();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<ExpirePendingBookingsWorker>();
    builder.Services.AddHostedService<DataRetentionWorker>();
}

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
    if (corsOptions.AllowedOrigins.Length > 0)
    {
        policy.WithOrigins(corsOptions.AllowedOrigins)
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .WithHeaders(
                "Accept",
                "Authorization",
                "Content-Type",
                "Idempotency-Key",
                "X-CSRF-Token")
            .AllowCredentials();
    }
}));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var rateLimitOptions = httpContext.RequestServices
            .GetRequiredService<IOptions<RateLimitingOptions>>()
            .Value;

        return RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitOptions.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitOptions.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            });
    });

    options.AddPolicy(RateLimitingPolicies.Authentication, httpContext =>
    {
        var rateLimitOptions = httpContext.RequestServices
            .GetRequiredService<IOptions<AuthRateLimitingOptions>>()
            .Value;

        return RateLimitPartition.GetFixedWindowLimiter(
            $"auth:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitOptions.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitOptions.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/problem+json";

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        }

        var problemDetails = ProblemDetailsFactory.Create(
            StatusCodes.Status429TooManyRequests,
            "rate_limit_exceeded",
            "Too Many Requests",
            "Too many requests. Try again later.");

        await context.HttpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);
    };
});

var app = builder.Build();

if (args.Contains("--migrate", StringComparer.Ordinal))
{
    await app.Services.MigrateDatabaseAsync();
    return;
}

_ = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseCors("Frontend");
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "AppointMed API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false })
    .DisableRateLimiting()
    .AllowAnonymous();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
    .DisableRateLimiting()
    .AllowAnonymous();
app.MapHealthChecks(
        "/health/ready",
        new HealthCheckOptions { Predicate = registration => registration.Tags.Contains("ready") })
    .DisableRateLimiting()
    .AllowAnonymous();
app.MapEndpoints();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync();
}

if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Database:SeedDevelopmentData"))
{
    await app.Services.SeedDevelopmentDataAsync();
}

await app.Services.SeedInitialAdminAsync();

app.Run();

public partial class Program;
