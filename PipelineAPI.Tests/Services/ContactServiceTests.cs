using FluentAssertions;
using Moq;
using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Contacts;
using PipelineAPI.Models.Enums;
using PipelineAPI.Repositories.Interfaces;
using PipelineAPI.Services;

namespace PipelineAPI.Tests.Services;

public class ContactServiceTests
{
    private readonly Mock<IContactRepository> _repoMock = new();
    private readonly ContactService _sut;

    private const int OwnerId = 1;

    public ContactServiceTests() => _sut = new ContactService(_repoMock.Object);

    private static Contact SampleContact(int id = 1, int ownerId = OwnerId) => new()
    {
        Id = id,
        FirstName = "John",
        LastName = "Doe",
        Email = "john@acme.com",
        Company = "Acme",
        Stage = PipelineStage.Lead,
        OwnerId = ownerId,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    // ---- GetByIdAsync ----

    [Fact]
    public async Task GetByIdAsync_ReturnsContactDto_WhenOwned()
    {
        _repoMock.Setup(r => r.GetByIdWithNotesAsync(1, OwnerId))
                 .ReturnsAsync(SampleContact());

        var dto = await _sut.GetByIdAsync(1, OwnerId);

        dto.Id.Should().Be(1);
        dto.Email.Should().Be("john@acme.com");
        dto.Stage.Should().Be("Lead");
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsKeyNotFound_WhenContactMissing()
    {
        _repoMock.Setup(r => r.GetByIdWithNotesAsync(99, OwnerId))
                 .ReturnsAsync((Contact?)null);

        await FluentActions.Awaiting(() => _sut.GetByIdAsync(99, OwnerId))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsKeyNotFound_WhenNotOwned()
    {
        // The owner-scoped repo returns null for a contact owned by someone else,
        // exactly as it does for a missing one — same exception, indistinguishable
        // to the caller (so ids can't be enumerated).
        _repoMock.Setup(r => r.GetByIdWithNotesAsync(1, OwnerId))
                 .ReturnsAsync((Contact?)null);

        await FluentActions.Awaiting(() => _sut.GetByIdAsync(1, OwnerId))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    // ---- CreateAsync ----

    [Fact]
    public async Task CreateAsync_AddsContact_AndReturnsDto()
    {
        _repoMock.Setup(r => r.EmailExistsAsync("john@acme.com", OwnerId)).ReturnsAsync(false);
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Contact>())).ReturnsAsync((Contact c) => c);

        var dto = new CreateContactDto
        {
            FirstName = "John", LastName = "Doe", Email = "john@acme.com", Company = "Acme"
        };

        var result = await _sut.CreateAsync(OwnerId, dto);

        result.Email.Should().Be("john@acme.com");
        result.Stage.Should().Be("Lead"); // new contacts start as Lead
        _repoMock.Verify(r => r.AddAsync(It.Is<Contact>(c => c.OwnerId == OwnerId)), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ThrowsArgumentException_WhenEmailExists()
    {
        _repoMock.Setup(r => r.EmailExistsAsync("john@acme.com", OwnerId)).ReturnsAsync(true);

        var dto = new CreateContactDto { FirstName = "John", LastName = "Doe", Email = "john@acme.com" };

        await FluentActions.Awaiting(() => _sut.CreateAsync(OwnerId, dto))
            .Should().ThrowAsync<ArgumentException>();

        // Crucial: assert the service stopped before writing to the database.
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Contact>()), Times.Never);
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    // ---- UpdateAsync ----

    [Fact]
    public async Task UpdateAsync_UpdatesFields_WhenOwned()
    {
        var contact = SampleContact();
        _repoMock.Setup(r => r.GetByIdAsync(1, OwnerId)).ReturnsAsync(contact);

        var dto = new UpdateContactDto
        {
            FirstName = "Jane", LastName = "Smith", Email = "jane@acme.com", Company = "NewCo"
        };

        await _sut.UpdateAsync(1, OwnerId, dto);

        contact.FirstName.Should().Be("Jane");
        contact.Email.Should().Be("jane@acme.com");
        _repoMock.Verify(r => r.UpdateAsync(contact), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsKeyNotFound_WhenNotOwned()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1, OwnerId)).ReturnsAsync((Contact?)null);

        var dto = new UpdateContactDto { FirstName = "Jane", LastName = "Smith", Email = "jane@acme.com" };

        await FluentActions.Awaiting(() => _sut.UpdateAsync(1, OwnerId, dto))
            .Should().ThrowAsync<KeyNotFoundException>();
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    // ---- ChangeStageAsync ----

    [Fact]
    public async Task ChangeStageAsync_UpdatesStage_WhenValid()
    {
        var contact = SampleContact();
        _repoMock.Setup(r => r.GetByIdAsync(1, OwnerId)).ReturnsAsync(contact);

        await _sut.ChangeStageAsync(1, OwnerId, "qualified"); // case-insensitive

        contact.Stage.Should().Be(PipelineStage.Qualified);
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ChangeStageAsync_ThrowsArgumentException_WhenStageInvalid()
    {
        await FluentActions.Awaiting(() => _sut.ChangeStageAsync(1, OwnerId, "Bogus"))
            .Should().ThrowAsync<ArgumentException>();

        // Stage is validated before any DB access — never even look up the contact.
        _repoMock.Verify(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    // ---- DeleteAsync ----

    [Fact]
    public async Task DeleteAsync_DeletesContact_WhenOwned()
    {
        var contact = SampleContact();
        _repoMock.Setup(r => r.GetByIdAsync(1, OwnerId)).ReturnsAsync(contact);

        await _sut.DeleteAsync(1, OwnerId);

        _repoMock.Verify(r => r.DeleteAsync(contact), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ThrowsKeyNotFound_WhenNotOwned()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1, OwnerId)).ReturnsAsync((Contact?)null);

        await FluentActions.Awaiting(() => _sut.DeleteAsync(1, OwnerId))
            .Should().ThrowAsync<KeyNotFoundException>();
        _repoMock.Verify(r => r.DeleteAsync(It.IsAny<Contact>()), Times.Never);
    }
}
