using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.Specialties.CreateSpecialty;

public sealed class CreateSpecialtyHandler
    : IRequestHandler<CreateSpecialtyRequest, Result<SpecialtyResponse>>
{
    private readonly AppDbContext _db;

    public CreateSpecialtyHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<SpecialtyResponse>> HandleAsync(
        CreateSpecialtyRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.Specialties.AnyAsync(
                specialty => specialty.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<SpecialtyResponse>.Failure(
                Error.Conflict("specialty_already_exists", "A specialty with this name already exists."));
        }

        var specialty = new Specialty
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = true,
        };

        _db.Specialties.Add(specialty);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<SpecialtyResponse>.Success(DoctorResponseFactory.ToSpecialty(specialty));
    }
}
