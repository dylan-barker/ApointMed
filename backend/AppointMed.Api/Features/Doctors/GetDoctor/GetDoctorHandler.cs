using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.GetDoctor;

public sealed class GetDoctorHandler : IRequestHandler<GetDoctorRequest, Result<DoctorProfileResponse>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetDoctorHandler(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<DoctorProfileResponse>> HandleAsync(
        GetDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors
            .AsNoTracking()
            .Include(candidate => candidate.User)
            .Include(candidate => candidate.Specialties)
                .ThenInclude(doctorSpecialty => doctorSpecialty.Specialty)
            .Include(candidate => candidate.Services)
                .ThenInclude(doctorService => doctorService.Service)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);

        if (doctor is null)
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var canManage = _currentUser.HasPermission(Permissions.DoctorsManage);
        var isOwner = _currentUser.UserId == doctor.UserId;
        if (!doctor.IsActive && !canManage && !isOwner)
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        return Result<DoctorProfileResponse>.Success(DoctorResponseFactory.ToProfile(doctor));
    }
}
