using Microsoft.EntityFrameworkCore;
using PipelineAPI.Data;
using PipelineAPI.Data.Entities;
using PipelineAPI.Repositories.Interfaces;

namespace PipelineAPI.Repositories;

public class NoteRepository : INoteRepository
{
    private readonly AppDbContext _db;
    public NoteRepository(AppDbContext db) => _db = db;

    public async Task<IEnumerable<Note>> GetByContactAsync(int contactId) =>
        await _db.Notes
                 .Where(n => n.ContactId == contactId)
                 .OrderByDescending(n => n.CreatedAt)
                 .ToListAsync();

    public Task<Note?> GetByIdAsync(int id, int contactId) =>
        _db.Notes.FirstOrDefaultAsync(n => n.Id == id && n.ContactId == contactId);

    public async Task<Note> AddAsync(Note note)
    {
        await _db.Notes.AddAsync(note);
        return note;
    }

    public Task DeleteAsync(Note note)
    {
        _db.Notes.Remove(note);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
