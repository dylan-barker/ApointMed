namespace AppointMed.Api.Common.Sorting;

public enum SortDirection
{
    Ascending,
    Descending,
}

public class SortParameters
{
    public const int MaxSortByLength = 64;

    public string? SortBy { get; set; }

    public SortDirection SortDirection { get; set; } = SortDirection.Ascending;
}
