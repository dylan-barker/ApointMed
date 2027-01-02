using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.Specialties.UpdateSpecialty;

public sealed class UpdateSpecialtyHandler
    : IRequestHandler<UpdateSpecialtyRequest, Result<SpecialtyResponse>>
{
    private readonly AppDbContext _db;

    public UpdateSpecialtyHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<SpecialtyResponse>> HandleAsync(
        UpdateSpecialtyRequest request,
        CancellationToken cancellationToken)
    {
        var specialty = await _db.Specialties.SingleOrDefaultAsync(
            candidate => candidate.Id == request.Id,
            cancellationToken);
        if (specialty is null)
        {
            return Result<SpecialtyResponse>.Failure(
                Error.NotFound("specialty_not_found", "Specialty was not found."));
        }

        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.Specialties.AnyAsync(
                candidate => candidate.Id != specialty.Id && candidate.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<SpecialtyResponse>.Failure(
                Error.Conflict("specialty_already_exists", "A specialty with this name already exists."));
        }

        specialty.Name = name;
        specialty.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        specialty.IsActive = request.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<SpecialtyResponse>.Success(DoctorResponseFactory.ToSpecialty(specialty));
    }
}
