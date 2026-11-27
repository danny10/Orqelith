using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrqelithAuth.Modules.Personal.Entities;

[Table("EspacioPersonal")]
public sealed class EspacioPersonal
{
    [Key, Column("ESPACIO_ID")] public Guid Id { get; set; } = Guid.NewGuid();
    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }
    [Required, MaxLength(100), Column("NOMBRE")] public string Nombre { get; set; } = string.Empty;
    [ConcurrencyCheck, Column("VERSION")] public Guid Version { get; set; } = Guid.NewGuid();
    [Column("CREADA_UTC")] public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;
    [Column("ACTUALIZADA_UTC")]
    public DateTimeOffset? ActualizadaUtc
    {
        get; set;
    }
}
