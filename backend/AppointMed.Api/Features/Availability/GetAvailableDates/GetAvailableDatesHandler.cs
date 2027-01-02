using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;

namespace AppointMed.Api.Features.Availability.GetAvailableDates;

public sealed class GetAvailableDatesHandler
    : IRequestHandler<GetAvailableDatesRequest, Result<AvailableDatesResponse>>
{
    private readonly IAvailabilityService _availabilityService;

    public GetAvailableDatesHandler(IAvailabilityService availabilityService)
    {
        _availabilityService = availabilityService;
    }

    public async Task<Result<AvailableDatesResponse>> HandleAsync(
        GetAvailableDatesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _availabilityService.GetScheduleAsync(
            new AvailabilityQuery(request.DoctorId, request.ServiceId, request.From, request.To),
            cancellationToken);

        if (result.IsFailure)
        {
            return Result<AvailableDatesResponse>.Failure(result.Error);
        }

        var schedule = result.Value;
        var dates = schedule.Days
            .Where(day => day.Slots.Count > 0)
            .Select(day => new AvailableDateResponse(day.Date, day.Slots.Count))
            .ToArray();

        return Result<AvailableDatesResponse>.Success(
            new AvailableDatesResponse(
                request.DoctorId,
                request.ServiceId,
                request.From,
                request.To,
                schedule.TimeZoneId,
                dates));
    }
}
