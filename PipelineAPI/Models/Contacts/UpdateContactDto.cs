using System.ComponentModel.DataAnnotations;

namespace PipelineAPI.Models.Contacts;

public class UpdateContactDto
{
    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    public string? Phone { get; set; }

    [StringLength(100)]
    public string? Company { get; set; }
}
