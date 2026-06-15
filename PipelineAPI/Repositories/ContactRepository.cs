using Microsoft.EntityFrameworkCore;
using PipelineAPI.Data;
using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Enums;
using PipelineAPI.Repositories.Interfaces;

namespace PipelineAPI.Repositories;

public class ContactRepository : IContactRepository
{
    private readonly AppDbContext _db;
    public ContactRepository(AppDbContext db) => _db = db;

    public Task<Contact?> GetByIdAsync(int id, int ownerId) =>
        _db.Contacts.FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId);

    public Task<Contact?> GetByIdWithNotesAsync(int id, int ownerId) =>
        _db.Contacts
           .Include(c => c.Notes)
           .FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId);

    public async Task<(IEnumerable<Contact> Items, int TotalCount)> GetPagedAsync(
        int ownerId, int page, int pageSize,
        string? search, string? stage, string? sortBy, string? sortDir)
    {
        // Start with the owner filter — this is the security boundary. A user
        // can only ever see rows where OwnerId matches their own id.
        var query = _db.Contacts.Where(c => c.OwnerId == ownerId);

        // Free-text search across the human-meaningful fields.
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c =>
                c.FirstName.Contains(search) ||
                c.LastName.Contains(search) ||
                c.Email.Contains(search) ||
                (c.Company != null && c.Company.Contains(search)));

        // Stage filter — parse the string to the enum so invalid values are
        // simply ignored rather than throwing.
        if (!string.IsNullOrWhiteSpace(stage) &&
            Enum.TryParse<PipelineStage>(stage, ignoreCase: true, out var parsedStage))
            query = query.Where(c => c.Stage == parsedStage);

        // Sort before paging — paging an unsorted query gives undefined order.
        query = (sortBy?.ToLower(), sortDir?.ToLower()) switch
        {
            ("email",     "desc") => query.OrderByDescending(c => c.Email),
            ("email",     _)      => query.OrderBy(c => c.Email),
            ("company",   "desc") => query.OrderByDescending(c => c.Company),
            ("company",   _)      => query.OrderBy(c => c.Company),
            ("lastname",  "desc") => query.OrderByDescending(c => c.LastName),
            ("lastname",  _)      => query.OrderBy(c => c.LastName),
            ("updatedat", "desc") => query.OrderByDescending(c => c.UpdatedAt),
            ("updatedat", _)      => query.OrderBy(c => c.UpdatedAt),
            (_,           "desc") => query.OrderByDescending(c => c.CreatedAt),
            _                     => query.OrderBy(c => c.CreatedAt)
        };

        // Nothing above this line has executed SQL — it has built an expression
        // tree. These two awaited calls each fire exactly one query.
        int total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public Task<bool> EmailExistsAsync(string email, int ownerId) =>
        _db.Contacts.AnyAsync(c => c.Email == email && c.OwnerId == ownerId);

    public async Task<Contact> AddAsync(Contact contact)
    {
        await _db.Contacts.AddAsync(contact);
        return contact;
    }

    public Task UpdateAsync(Contact contact)
    {
        _db.Contacts.Update(contact);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Contact contact)
    {
        _db.Contacts.Remove(contact);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
