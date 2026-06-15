using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PipelineAPI.Models.Notes;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Controllers;

[ApiController]
[Route("api/contacts/{contactId:int}/notes")]
[Authorize]
public class NotesController : ControllerBase
{
    private readonly INoteService _service;
    public NotesController(INoteService service) => _service = service;

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll(int contactId)
        => Ok(await _service.GetNotesAsync(contactId, GetUserId()));

    [HttpPost]
    public async Task<IActionResult> Create(int contactId, CreateNoteDto dto)
    {
        var created = await _service.AddNoteAsync(contactId, GetUserId(), dto);
        return CreatedAtAction(nameof(GetAll), new { contactId }, created);
    }

    [HttpDelete("{noteId:int}")]
    public async Task<IActionResult> Delete(int contactId, int noteId)
    {
        await _service.DeleteNoteAsync(contactId, noteId, GetUserId());
        return NoContent();
    }
}
