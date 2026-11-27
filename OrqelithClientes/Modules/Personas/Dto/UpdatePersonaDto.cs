using System.ComponentModel.DataAnnotations;

namespace OrqelithClientes.Modules.Personas.Dto;

public sealed class UpdatePersonaDto
{
    [StringLength(120)]
    public string? Nombres
    {
        get; set;
    }
    [StringLength(120)]
    public string? Apellidos
    {
        get; set;
    }
    [StringLength(240)]
    public string? RazonSocial
    {
        get; set;
    }
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;
    [StringLength(30)]
    public string? Telefono
    {
        get; set;
    }
    [StringLength(250)]
    public string? Direccion
    {
        get; set;
    }
    [StringLength(100)]
    public string? Ciudad
    {
        get; set;
    }
    [StringLength(100)]
    public string? Departamento
    {
        get; set;
    }
    [Required, StringLength(80)]
    public string Pais { get; set; } = "Colombia";
    public bool Activo { get; set; } = true;
}
