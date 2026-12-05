using System.ComponentModel.DataAnnotations;

namespace StudentHub.Api.Models;

public sealed class StudentRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Specialty { get; init; } = string.Empty;

    [Range(1, 6)]
    public short Course { get; init; }
}

