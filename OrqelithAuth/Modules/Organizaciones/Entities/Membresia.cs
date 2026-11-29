using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace OrqelithAuth.Modules.Organizaciones.Entities;

[Table("Membresia")]
public sealed class Membresia
{
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }
    [Required, MaxLength(40), Column("ROL")] public string Rol { get; set; } = "Operador";
    // Permisos solo para operador. Separación por coma, allowlist estricta.
    [Required, MaxLength(1000), Column("PERMISOS")] public string Permisos { get; set; } = "";
    [Column("ACTIVA")] public bool Activa { get; set; } = true;
    [Timestamp, Column("ROW_VERSION")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public Organizacion Organizacion { get; set; } = null!;
    public OrqelithAuth.Modules.Users.Entities.Usuario Usuario { get; set; } = null!;
}
