namespace PipelineAPI.Data.Entities;

/// <summary>
/// A timestamped note logged against a contact. Immutable once created —
/// notes are added and deleted, never edited.
/// </summary>
public class Note
{
    public int Id { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // FK to the parent contact. Cascade-deleted when the contact is removed.
    public int ContactId { get; set; }
    public Contact? Contact { get; set; }
}
