using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Auth;

namespace PipelineAPI.Services.Interfaces;

public interface ITokenService
{
    /// <summary>Generate a signed JWT for the user, with its expiry timestamp.</summary>
    AuthResponseDto GenerateToken(User user);
}
