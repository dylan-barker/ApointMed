using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.SearchDoctors;

public sealed class SearchDoctorsHandler
    : IRequestHandler<SearchDoctorsRequest, Result<PagedResult<DoctorSummaryResponse>>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public SearchDoctorsHandler(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedResult<DoctorSummaryResponse>>> HandleAsync(
        SearchDoctorsRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.Doctors
            .AsNoTracking()
            .Include(doctor => doctor.User)
            .Include(doctor => doctor.Specialties)
                .ThenInclude(doctorSpecialty => doctorSpecialty.Specialty)
            .Include(doctor => doctor.Services)
                .ThenInclude(doctorService => doctorService.Service)
            .AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(doctor =>
                EF.Functions.ILike(doctor.User.FirstName, pattern) ||
                EF.Functions.ILike(doctor.User.LastName, pattern) ||
                EF.Functions.ILike(doctor.User.Email!, pattern) ||
                (doctor.PracticeNumber != null && EF.Functions.ILike(doctor.PracticeNumber, pattern)));
        }

        if (request.SpecialtyId is not null)
        {
            query = query.Where(doctor =>
                doctor.Specialties.Any(specialty => specialty.SpecialtyId == request.SpecialtyId.Value));
        }

        if (request.ServiceId is not null)
        {
            query = query.Where(doctor =>
                doctor.Services.Any(service => service.ServiceId == request.ServiceId.Value));
        }

        if (_currentUser.HasPermission(Permissions.DoctorsManage))
        {
            if (request.IsActive is not null)
            {
                query = query.Where(doctor => doctor.IsActive == request.IsActive.Value);
            }
        }
        else
        {
            query = query.Where(doctor => doctor.IsActive);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var doctors = await query
            .OrderBy(doctor => doctor.User.LastName)
            .ThenBy(doctor => doctor.User.FirstName)
            .ThenBy(doctor => doctor.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = doctors.Select(DoctorResponseFactory.ToSummary).ToArray();
        return Result<PagedResult<DoctorSummaryResponse>>.Success(
            new PagedResult<DoctorSummaryResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
