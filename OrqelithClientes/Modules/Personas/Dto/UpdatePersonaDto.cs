using System.ComponentModel.DataAnnotations;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Dto;

public sealed class UpdatePersonaDto
{
    [Required, MinLength(8), MaxLength(8)]
    public byte[]? RowVersion
    {
        get; set;
    }

    [StringLength(ClienteFieldLimits.Nombres)]
    public string? Nombres
    {
        get; set;
    }
    [StringLength(ClienteFieldLimits.Apellidos)]
    public string? Apellidos
    {
        get; set;
    }
    [StringLength(ClienteFieldLimits.RazonSocial)]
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
