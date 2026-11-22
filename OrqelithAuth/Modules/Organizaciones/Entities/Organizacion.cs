using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace OrqelithAuth.Modules.Organizaciones.Entities;
[Microsoft.EntityFrameworkCore.Index(nameof(Nombre), nameof(Id), Name = "IX_Organizacion_NOMBRE_ID")]
[Table("Organizacion")]
public sealed class Organizacion
{
    [Key, Column("ORGANIZACION_ID")] public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(180), Column("NOMBRE")] public string Nombre { get; set; } = string.Empty;
    [Column("ACTIVA")] public bool Activa { get; set; } = true;
    [Column("CREADA_UTC")] public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;
}
