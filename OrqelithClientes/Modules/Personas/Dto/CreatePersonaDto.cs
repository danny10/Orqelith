using System.ComponentModel.DataAnnotations;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Dto;

public sealed class CreatePersonaDto
{
    [Required]
    public TipoPersona TipoPersona
    {
        get; set;
    }
    [Required, StringLength(15)]
    public string TipoDocumento { get; set; } = string.Empty;
    [Required, StringLength(30)]
    public string NumeroDocumento { get; set; } = string.Empty;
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
}
