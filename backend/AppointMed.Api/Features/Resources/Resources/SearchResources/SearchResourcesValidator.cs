using AppointMed.Api.Common.Pagination;
using FluentValidation;

namespace AppointMed.Api.Features.Resources.Resources.SearchResources;

public sealed class SearchResourcesValidator : AbstractValidator<SearchResourcesRequest>
{
    public SearchResourcesValidator()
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
