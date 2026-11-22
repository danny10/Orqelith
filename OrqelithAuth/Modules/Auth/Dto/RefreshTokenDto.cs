using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Auth.Dto;

public sealed class RefreshTokenDto
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
