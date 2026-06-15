namespace PipelineAPI.Models.Notes;

public class NoteResponseDto
{
    public int Id { get; init; }
    public string Body { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
