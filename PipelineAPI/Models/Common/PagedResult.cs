namespace PipelineAPI.Models.Common;

/// <summary>
/// Pagination envelope. The computed properties save the client from doing the
/// "is there a next page?" math itself.
/// </summary>
public class PagedResult<T>
{
    public IEnumerable<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
