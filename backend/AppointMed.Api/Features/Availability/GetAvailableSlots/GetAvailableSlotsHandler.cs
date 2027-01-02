using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;

namespace AppointMed.Api.Features.Availability.GetAvailableSlots;

public sealed class GetAvailableSlotsHandler
    : IRequestHandler<GetAvailableSlotsRequest, Result<AvailableSlotsResponse>>
{
    private readonly IAvailabilityService _availabilityService;

    public GetAvailableSlotsHandler(IAvailabilityService availabilityService)
    {
        _availabilityService = availabilityService;
    }

    public async Task<Result<AvailableSlotsResponse>> HandleAsync(
        GetAvailableSlotsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _availabilityService.GetScheduleAsync(
            new AvailabilityQuery(request.DoctorId, request.ServiceId, request.Date, request.Date),
            cancellationToken);

        if (result.IsFailure)
        {
            return Result<AvailableSlotsResponse>.Failure(result.Error);
        }

        var schedule = result.Value;
        var day = schedule.Days.Single(candidate => candidate.Date == request.Date);
        var slots = day.Slots.Select(AvailabilityResponseFactory.ToSlot).ToArray();

        return Result<AvailableSlotsResponse>.Success(
            new AvailableSlotsResponse(
                request.DoctorId,
                request.ServiceId,
                request.Date,
                schedule.TimeZoneId,
                schedule.ServiceDurationMinutes,
                slots));
    }
}
