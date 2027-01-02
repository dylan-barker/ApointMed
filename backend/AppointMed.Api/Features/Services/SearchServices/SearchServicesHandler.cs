using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Services.SearchServices;

public sealed class SearchServicesHandler
    : IRequestHandler<SearchServicesRequest, Result<PagedResult<ServiceSummaryResponse>>>
{
    private readonly AppDbContext _db;

    public SearchServicesHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PagedResult<ServiceSummaryResponse>>> HandleAsync(
        SearchServicesRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.Services
            .AsNoTracking()
            .Include(service => service.RequiredResourceTypes)
                .ThenInclude(requirement => requirement.ResourceType)
            .Include(service => service.Doctors)
                .ThenInclude(doctorService => doctorService.Doctor)
                    .ThenInclude(doctor => doctor!.User)
            .AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(service =>
                EF.Functions.ILike(service.Name, pattern) ||
                (service.Description != null && EF.Functions.ILike(service.Description, pattern)));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(service => service.IsActive == request.IsActive.Value);
        }

        if (request.DoctorId is not null)
        {
            query = query.Where(service =>
                service.Doctors.Any(doctorService => doctorService.DoctorId == request.DoctorId.Value));
        }

        if (request.ResourceTypeId is not null)
        {
            query = query.Where(service =>
                service.RequiredResourceTypes.Any(requirement =>
                    requirement.ResourceTypeId == request.ResourceTypeId.Value));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var services = await query
            .OrderBy(service => service.Name)
            .ThenBy(service => service.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = services.Select(ServiceResponseFactory.ToSummary).ToArray();
        return Result<PagedResult<ServiceSummaryResponse>>.Success(
            new PagedResult<ServiceSummaryResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
