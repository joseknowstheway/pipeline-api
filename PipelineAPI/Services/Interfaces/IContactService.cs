using PipelineAPI.Models.Common;
using PipelineAPI.Models.Contacts;

namespace PipelineAPI.Services.Interfaces;

public interface IContactService
{
    Task<PagedResult<ContactResponseDto>> GetPagedAsync(int ownerId, ContactsQueryParams query);
    Task<ContactResponseDto> GetByIdAsync(int id, int ownerId);
    Task<ContactResponseDto> CreateAsync(int ownerId, CreateContactDto dto);
    Task UpdateAsync(int id, int ownerId, UpdateContactDto dto);
    Task ChangeStageAsync(int id, int ownerId, string stage);
    Task DeleteAsync(int id, int ownerId);
}
