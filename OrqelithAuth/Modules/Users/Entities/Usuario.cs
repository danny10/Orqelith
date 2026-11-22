using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace OrqelithAuth.Modules.Users.Entities;

[Table("Usuario")]
public sealed class Usuario : IdentityUser<Guid>
{
    [Required]
    [MaxLength(180)]
    [Column("NOMBRE_COMPLETO")]
    public string NombreCompleto { get; set; } = string.Empty;
    [Column("ACTIVO")]
    public bool Activo { get; set; } = true;
    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
}
