using PipelineAPI.Models.Enums;
using PipelineAPI.Models.Notes;

namespace PipelineAPI.Models.Contacts;

/// <summary>
/// The contact shape returned over the wire. Deliberately excludes OwnerId and
/// any internal/audit fields so the API contract is decoupled from the entity.
/// </summary>
public class ContactResponseDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Company { get; init; }
    public string Stage { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    // Only populated by the single-contact endpoint (GetByIdWithNotes).
    public List<NoteResponseDto>? Notes { get; init; }
}
