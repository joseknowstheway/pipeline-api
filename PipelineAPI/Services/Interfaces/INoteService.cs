using PipelineAPI.Models.Notes;

namespace PipelineAPI.Services.Interfaces;

public interface INoteService
{
    Task<IEnumerable<NoteResponseDto>> GetNotesAsync(int contactId, int ownerId);
    Task<NoteResponseDto> AddNoteAsync(int contactId, int ownerId, CreateNoteDto dto);
    Task DeleteNoteAsync(int contactId, int noteId, int ownerId);
}
