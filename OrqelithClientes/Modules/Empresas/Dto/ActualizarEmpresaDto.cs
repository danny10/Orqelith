using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Empresas.Dto;

/// <summary>PUT completo de datos empresariales. El NIT no se modifica en esta operación.</summary>
public sealed class ActualizarEmpresaDto
{
    [Required, MinLength(8), MaxLength(8)]
    public byte[]? RowVersion
    {
        get; set;
    }

    // null explícito solo cuando no existe aún el detalle empresarial.
    [JsonRequired, MinLength(8), MaxLength(8)]
    public byte[]? EmpresaRowVersion
    {
        get; set;
    }

    [Required, StringLength(ClienteFieldLimits.RazonSocial)]
    public string RazonSocial { get; set; } = string.Empty;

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

    [StringLength(240)]
    public string? NombreComercial
    {
        get; set;
    }

    [StringLength(180)]
    public string? RepresentanteLegal
    {
        get; set;
    }

    [StringLength(10)]
    public string? ActividadEconomicaCiiu
    {
        get; set;
    }

    [StringLength(50)]
    public string? MatriculaMercantil
    {
        get; set;
    }

    [RegularExpression("^[0-9]$", ErrorMessage = "El dígito de verificación debe estar entre 0 y 9.")]
    public string? DigitoVerificacion
    {
        get; set;
    }
}
