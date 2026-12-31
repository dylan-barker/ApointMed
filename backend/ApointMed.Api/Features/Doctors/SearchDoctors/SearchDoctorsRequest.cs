using ApointMed.Api.Common.Pagination;

namespace ApointMed.Api.Features.Doctors.SearchDoctors;

public sealed class SearchDoctorsRequest : PaginationParameters
{
    public string? Search { get; init; }

    public Guid? SpecialtyId { get; init; }

    public Guid? ServiceId { get; init; }

    public bool? IsActive { get; init; }
}
