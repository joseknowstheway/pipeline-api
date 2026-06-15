using PipelineAPI.Models.Enums;

namespace PipelineAPI.Data.Entities;

/// <summary>
/// A contact in a user's sales pipeline. Always scoped to its owner — a contact
/// is only ever visible to the user identified by <see cref="OwnerId"/>.
/// </summary>
public class Contact
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public PipelineStage Stage { get; set; } = PipelineStage.Lead;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // FK to the owning user — the security boundary for every query.
    public int OwnerId { get; set; }
    public User? Owner { get; set; }

    // Navigation: notes logged against this contact.
    public List<Note> Notes { get; set; } = new();
}
