using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Auth;
using PipelineAPI.Repositories.Interfaces;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokens;

    public AuthService(IUserRepository users, ITokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _users.EmailExistsAsync(email))
            throw new ArgumentException("Email is already in use.");

        var user = new User
        {
            Email = email,
            // bcrypt: salted, slow-by-design hash. Plaintext is never stored.
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            CreatedAt = DateTime.UtcNow
        };

        await _users.AddAsync(user);
        await _users.SaveChangesAsync();

        return _tokens.GenerateToken(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email);

        // Same exception whether the email is unknown or the password is wrong —
        // never reveal which half failed (prevents account enumeration).
        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        return _tokens.GenerateToken(user);
    }
}
