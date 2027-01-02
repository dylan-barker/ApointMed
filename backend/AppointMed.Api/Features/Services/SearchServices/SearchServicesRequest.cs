using AppointMed.Api.Common.Pagination;

namespace AppointMed.Api.Features.Services.SearchServices;

public sealed class SearchServicesRequest : PaginationParameters
{
    public string? Search { get; init; }

    public bool? IsActive { get; init; }

    public Guid? DoctorId { get; init; }

    public Guid? ResourceTypeId { get; init; }
}
