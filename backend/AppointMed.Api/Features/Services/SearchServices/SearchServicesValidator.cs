using AppointMed.Api.Common.Pagination;
using FluentValidation;

namespace AppointMed.Api.Features.Services.SearchServices;

public sealed class SearchServicesValidator : AbstractValidator<SearchServicesRequest>
{
    public SearchServicesValidator()
    {
        RuleFor(request => request.Page)
            .GreaterThanOrEqualTo(1)
            .When(request => request.Page is not null);

        RuleFor(request => request.PageSize)
            .InclusiveBetween(1, PaginationParameters.MaxPageSize)
            .When(request => request.PageSize is not null);

        RuleFor(request => request.Search)
            .MaximumLength(100)
            .When(request => request.Search is not null);
    }
}
