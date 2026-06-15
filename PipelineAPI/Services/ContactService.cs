using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Common;
using PipelineAPI.Models.Contacts;
using PipelineAPI.Models.Enums;
using PipelineAPI.Models.Notes;
using PipelineAPI.Repositories.Interfaces;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Services;

public class ContactService : IContactService
{
    private readonly IContactRepository _contacts;
    public ContactService(IContactRepository contacts) => _contacts = contacts;

    public async Task<PagedResult<ContactResponseDto>> GetPagedAsync(int ownerId, ContactsQueryParams q)
    {
        var (items, total) = await _contacts.GetPagedAsync(
            ownerId, q.Page, q.PageSize, q.Search, q.Stage, q.SortBy, q.SortDir);

        return new PagedResult<ContactResponseDto>
        {
            Items = items.Select(MapToDto),
            Page = q.Page,
            PageSize = q.PageSize,
            TotalCount = total
        };
    }

    public async Task<ContactResponseDto> GetByIdAsync(int id, int ownerId)
    {
        var contact = await _contacts.GetByIdWithNotesAsync(id, ownerId)
            ?? throw new KeyNotFoundException($"Contact {id} not found.");

        return MapToDto(contact, includeNotes: true);
    }

    public async Task<ContactResponseDto> CreateAsync(int ownerId, CreateContactDto dto)
    {
        var email = dto.Email.Trim();

        if (await _contacts.EmailExistsAsync(email, ownerId))
            throw new ArgumentException("A contact with this email already exists.");

        var contact = new Contact
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            Phone = dto.Phone,
            Company = dto.Company,
            Stage = PipelineStage.Lead,
            OwnerId = ownerId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _contacts.AddAsync(contact);
        await _contacts.SaveChangesAsync();

        return MapToDto(contact);
    }

    public async Task UpdateAsync(int id, int ownerId, UpdateContactDto dto)
    {
        var contact = await _contacts.GetByIdAsync(id, ownerId)
            ?? throw new KeyNotFoundException($"Contact {id} not found.");

        contact.FirstName = dto.FirstName.Trim();
        contact.LastName = dto.LastName.Trim();
        contact.Email = dto.Email.Trim();
        contact.Phone = dto.Phone;
        contact.Company = dto.Company;
        contact.UpdatedAt = DateTime.UtcNow;

        await _contacts.UpdateAsync(contact);
        await _contacts.SaveChangesAsync();
    }

    public async Task ChangeStageAsync(int id, int ownerId, string stage)
    {
        if (!Enum.TryParse<PipelineStage>(stage, ignoreCase: true, out var parsed))
            throw new ArgumentException(
                $"'{stage}' is not a valid stage. Valid: {string.Join(", ", Enum.GetNames<PipelineStage>())}.");

        var contact = await _contacts.GetByIdAsync(id, ownerId)
            ?? throw new KeyNotFoundException($"Contact {id} not found.");

        contact.Stage = parsed;
        contact.UpdatedAt = DateTime.UtcNow;

        await _contacts.UpdateAsync(contact);
        await _contacts.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id, int ownerId)
    {
        var contact = await _contacts.GetByIdAsync(id, ownerId)
            ?? throw new KeyNotFoundException($"Contact {id} not found.");

        await _contacts.DeleteAsync(contact);
        await _contacts.SaveChangesAsync();
    }

    private static ContactResponseDto MapToDto(Contact c) => MapToDto(c, includeNotes: false);

    private static ContactResponseDto MapToDto(Contact c, bool includeNotes) => new()
    {
        Id = c.Id,
        FirstName = c.FirstName,
        LastName = c.LastName,
        Email = c.Email,
        Phone = c.Phone,
        Company = c.Company,
        Stage = c.Stage.ToString(),
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
        Notes = includeNotes
            ? c.Notes
               .OrderByDescending(n => n.CreatedAt)
               .Select(n => new NoteResponseDto { Id = n.Id, Body = n.Body, CreatedAt = n.CreatedAt })
               .ToList()
            : null
    };
}
