using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PipelineAPI.Models.Contacts;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Controllers;

[ApiController]
[Route("api/contacts")]
[Authorize]
public class ContactsController : ControllerBase
{
    private readonly IContactService _service;
    public ContactsController(IContactService service) => _service = service;

    // The owner id comes from the validated token's sub claim — never from the
    // request body or query string, so it can't be spoofed by the caller.
    private int GetUserId() =>
        int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ContactsQueryParams q)
        => Ok(await _service.GetPagedAsync(GetUserId(), q));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
        => Ok(await _service.GetByIdAsync(id, GetUserId()));

    [HttpPost]
    public async Task<IActionResult> Create(CreateContactDto dto)
    {
        var created = await _service.CreateAsync(GetUserId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateContactDto dto)
    {
        await _service.UpdateAsync(id, GetUserId(), dto);
        return NoContent();
    }

    [HttpPatch("{id:int}/stage")]
    public async Task<IActionResult> ChangeStage(int id, [FromBody] string stage)
    {
        await _service.ChangeStageAsync(id, GetUserId(), stage);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id, GetUserId());
        return NoContent();
    }
}
