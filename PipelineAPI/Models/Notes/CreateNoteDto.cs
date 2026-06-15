using System.ComponentModel.DataAnnotations;

namespace PipelineAPI.Models.Notes;

public class CreateNoteDto
{
    [Required, StringLength(2000)]
    public string Body { get; set; } = string.Empty;
}
