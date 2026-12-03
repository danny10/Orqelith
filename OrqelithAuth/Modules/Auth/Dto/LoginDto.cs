using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Auth.Dto;

public sealed class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
    // Obligatorio únicamente cuando el usuario activó autenticación multifactor.
    [MaxLength(32)]
    public string? CodigoMfa
    {
        get; set;
    }
}
