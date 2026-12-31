using ApointMed.Api.Common.Pagination;

namespace ApointMed.Api.Features.Doctors.Specialties.ListSpecialties;

public sealed class ListSpecialtiesRequest : PaginationParameters
{
    public string? Search { get; init; }

    public bool? IsActive { get; init; }
}
