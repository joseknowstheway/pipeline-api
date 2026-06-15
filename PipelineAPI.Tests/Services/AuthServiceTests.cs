using FluentAssertions;
using Moq;
using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Auth;
using PipelineAPI.Repositories.Interfaces;
using PipelineAPI.Services;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _usersMock = new();
    private readonly Mock<ITokenService> _tokensMock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        // The token service is a collaborator we don't want to exercise here —
        // stub it to return a fixed token so we can assert auth logic in isolation.
        _tokensMock.Setup(t => t.GenerateToken(It.IsAny<User>()))
                   .Returns(new AuthResponseDto { Token = "fake.jwt.token", ExpiresAt = DateTime.UtcNow });

        _sut = new AuthService(_usersMock.Object, _tokensMock.Object);
    }

    // ---- RegisterAsync ----

    [Fact]
    public async Task RegisterAsync_CreatesUser_WhenEmailUnique()
    {
        _usersMock.Setup(r => r.EmailExistsAsync("new@example.com")).ReturnsAsync(false);
        _usersMock.Setup(r => r.AddAsync(It.IsAny<User>())).ReturnsAsync((User u) => u);

        var result = await _sut.RegisterAsync(new RegisterDto { Email = "new@example.com", Password = "password123" });

        result.Token.Should().Be("fake.jwt.token");
        // The persisted user must carry a bcrypt hash, never the raw password.
        _usersMock.Verify(r => r.AddAsync(It.Is<User>(u =>
            u.Email == "new@example.com" &&
            u.PasswordHash != "password123" &&
            u.PasswordHash.Length > 0)), Times.Once);
        _usersMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsArgumentException_WhenEmailTaken()
    {
        _usersMock.Setup(r => r.EmailExistsAsync("taken@example.com")).ReturnsAsync(true);

        await FluentActions.Awaiting(() =>
                _sut.RegisterAsync(new RegisterDto { Email = "taken@example.com", Password = "password123" }))
            .Should().ThrowAsync<ArgumentException>();

        _usersMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    // ---- LoginAsync ----

    [Fact]
    public async Task LoginAsync_ReturnsToken_WhenCredentialsValid()
    {
        var user = new User
        {
            Id = 1,
            Email = "alice@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123")
        };
        _usersMock.Setup(r => r.GetByEmailAsync("alice@example.com")).ReturnsAsync(user);

        var result = await _sut.LoginAsync(new LoginDto { Email = "alice@example.com", Password = "password123" });

        result.Token.Should().Be("fake.jwt.token");
        _tokensMock.Verify(t => t.GenerateToken(user), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ThrowsUnauthorized_WhenEmailNotFound()
    {
        _usersMock.Setup(r => r.GetByEmailAsync("ghost@example.com")).ReturnsAsync((User?)null);

        await FluentActions.Awaiting(() =>
                _sut.LoginAsync(new LoginDto { Email = "ghost@example.com", Password = "password123" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();

        _tokensMock.Verify(t => t.GenerateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ThrowsUnauthorized_WhenPasswordWrong()
    {
        var user = new User
        {
            Id = 1,
            Email = "alice@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123")
        };
        _usersMock.Setup(r => r.GetByEmailAsync("alice@example.com")).ReturnsAsync(user);

        await FluentActions.Awaiting(() =>
                _sut.LoginAsync(new LoginDto { Email = "alice@example.com", Password = "wrongpassword" }))
            .Should().ThrowAsync<UnauthorizedAccessException>();

        _tokensMock.Verify(t => t.GenerateToken(It.IsAny<User>()), Times.Never);
    }
}
