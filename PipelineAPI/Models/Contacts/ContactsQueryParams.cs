namespace PipelineAPI.Models.Contacts;

/// <summary>
/// Binds the query string for GET /api/contacts. PageSize is clamped so a client
/// can't request an unbounded page.
/// </summary>
public class ContactsQueryParams
{
    private const int MaxPageSize = 50;

    private int _page = 1;
    private int _pageSize = 10;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 1 : (value > MaxPageSize ? MaxPageSize : value);
    }

    public string? Search { get; set; }
    public string? Stage { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
