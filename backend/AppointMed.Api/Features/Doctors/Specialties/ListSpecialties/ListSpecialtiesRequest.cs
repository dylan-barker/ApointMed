using AppointMed.Api.Common.Pagination;

namespace AppointMed.Api.Features.Doctors.Specialties.ListSpecialties;

public sealed class ListSpecialtiesRequest : PaginationParameters
{
    public string? Search { get; init; }

    public bool? IsActive { get; init; }
}
