using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Services.DeactivateService;

public sealed class DeactivateServiceHandler
    : IRequestHandler<DeactivateServiceRequest, Result<ServiceResponse>>
{
    private readonly AppDbContext _db;

    public DeactivateServiceHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ServiceResponse>> HandleAsync(
        DeactivateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await _db.Services
            .Include(candidate => candidate.RequiredResourceTypes)
                .ThenInclude(requirement => requirement.ResourceType)
            .Include(candidate => candidate.Doctors)
                .ThenInclude(doctorService => doctorService.Doctor)
                    .ThenInclude(doctor => doctor!.User)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);

        if (service is null)
        {
            return Result<ServiceResponse>.Failure(
                Error.NotFound("service_not_found", "Service was not found."));
        }

        service.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ServiceResponse>.Success(ServiceResponseFactory.ToResponse(service));
    }
}
