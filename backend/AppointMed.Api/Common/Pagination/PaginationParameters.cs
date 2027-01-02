namespace AppointMed.Api.Common.Pagination;

public class PaginationParameters
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int? Page { get; set; } = 1;

    public int? PageSize { get; set; } = DefaultPageSize;

    public int NormalizedPage => Page is null or < 1 ? 1 : Page.Value;

    public int NormalizedPageSize => PageSize switch
    {
        null or < 1 => DefaultPageSize,
        > MaxPageSize => MaxPageSize,
        _ => PageSize.Value,
    };

    public int Skip => (NormalizedPage - 1) * NormalizedPageSize;
}
