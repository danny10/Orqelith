using System.ComponentModel.DataAnnotations;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Empresas.Dto;

/// <summary>Compatible con los campos empresariales del POST anterior de /api/empresas.</summary>
public sealed class CrearEmpresaDto
{
    [Required, StringLength(15)]
    public string TipoDocumento { get; set; } = "NIT";

    [Required, StringLength(30)]
    public string NumeroDocumento { get; set; } = string.Empty;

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
