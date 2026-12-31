using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Availability;

namespace ApointMed.Api.Features.Availability.GetAvailableSlots;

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
