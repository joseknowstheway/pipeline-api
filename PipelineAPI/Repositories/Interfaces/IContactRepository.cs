using PipelineAPI.Data.Entities;

namespace PipelineAPI.Repositories.Interfaces;

public interface IContactRepository
{
    Task<Contact?> GetByIdAsync(int id, int ownerId);
    Task<Contact?> GetByIdWithNotesAsync(int id, int ownerId);
    Task<(IEnumerable<Contact> Items, int TotalCount)> GetPagedAsync(
        int ownerId, int page, int pageSize,
        string? search, string? stage, string? sortBy, string? sortDir);
    Task<bool> EmailExistsAsync(string email, int ownerId);
    Task<Contact> AddAsync(Contact contact);
    Task UpdateAsync(Contact contact);
    Task DeleteAsync(Contact contact);
    Task SaveChangesAsync();
}
