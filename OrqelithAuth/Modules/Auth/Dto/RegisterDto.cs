using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Auth.Dto;

public sealed class RegisterDto
{
    [Required, StringLength(180, MinimumLength = 3)]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
