using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.Specialties.ListSpecialties;

public sealed class ListSpecialtiesHandler
    : IRequestHandler<ListSpecialtiesRequest, Result<PagedResult<SpecialtyResponse>>>
{
    private readonly AppDbContext _db;

    public ListSpecialtiesHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PagedResult<SpecialtyResponse>>> HandleAsync(
        ListSpecialtiesRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.Specialties.AsNoTracking().AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(specialty => EF.Functions.ILike(specialty.Name, pattern));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(specialty => specialty.IsActive == request.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var specialties = await query
            .OrderBy(specialty => specialty.Name)
            .ThenBy(specialty => specialty.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = specialties.Select(DoctorResponseFactory.ToSpecialty).ToArray();
        return Result<PagedResult<SpecialtyResponse>>.Success(
            new PagedResult<SpecialtyResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
