using PipelineAPI.Data.Entities;

namespace PipelineAPI.Repositories.Interfaces;

public interface INoteRepository
{
    Task<IEnumerable<Note>> GetByContactAsync(int contactId);
    Task<Note?> GetByIdAsync(int id, int contactId);
    Task<Note> AddAsync(Note note);
    Task DeleteAsync(Note note);
    Task SaveChangesAsync();
}
