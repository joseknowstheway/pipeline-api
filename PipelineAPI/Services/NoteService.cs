using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Notes;
using PipelineAPI.Repositories.Interfaces;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Services;

public class NoteService : INoteService
{
    private readonly IContactRepository _contacts;
    private readonly INoteRepository _notes;

    public NoteService(IContactRepository contacts, INoteRepository notes)
    {
        _contacts = contacts;
        _notes = notes;
    }

    public async Task<IEnumerable<NoteResponseDto>> GetNotesAsync(int contactId, int ownerId)
    {
        // Verify the contact exists AND belongs to this user before returning any
        // notes — the ownership gate is here, not just on the route.
        await EnsureOwnedContactAsync(contactId, ownerId);

        var notes = await _notes.GetByContactAsync(contactId);
        return notes.Select(MapToDto);
    }

    public async Task<NoteResponseDto> AddNoteAsync(int contactId, int ownerId, CreateNoteDto dto)
    {
        await EnsureOwnedContactAsync(contactId, ownerId);

        var note = new Note
        {
            Body = dto.Body.Trim(),
            ContactId = contactId,
            CreatedAt = DateTime.UtcNow
        };

        await _notes.AddAsync(note);
        await _notes.SaveChangesAsync();

        return MapToDto(note);
    }

    public async Task DeleteNoteAsync(int contactId, int noteId, int ownerId)
    {
        await EnsureOwnedContactAsync(contactId, ownerId);

        var note = await _notes.GetByIdAsync(noteId, contactId)
            ?? throw new KeyNotFoundException($"Note {noteId} not found.");

        await _notes.DeleteAsync(note);
        await _notes.SaveChangesAsync();
    }

    // A user who knows another user's contact id must not reach its notes. If the
    // contact isn't owned, this throws KeyNotFound -> 404 (resource is invisible).
    private async Task EnsureOwnedContactAsync(int contactId, int ownerId)
    {
        _ = await _contacts.GetByIdAsync(contactId, ownerId)
            ?? throw new KeyNotFoundException($"Contact {contactId} not found.");
    }

    private static NoteResponseDto MapToDto(Note n) => new()
    {
        Id = n.Id,
        Body = n.Body,
        CreatedAt = n.CreatedAt
    };
}
