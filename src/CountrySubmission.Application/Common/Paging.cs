namespace CountrySubmission.Application.Common;

/// <param name="Number">One-based page number.</param>
/// <param name="Size">Items per page.</param>
public sealed record PageRequest(int Number, int Size)
{
    public const int DefaultSize = 20;
    public const int MaxSize = 100;

    /// <summary>Keeps the row offset well inside the range of an <see cref="int"/>.</summary>
    public const int MaxNumber = 1_000_000;

    public int Offset => (Number - 1) * Size;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
