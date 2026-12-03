using System;
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Empresas.Dto;

/// <summary>
/// Mantiene los campos de PersonaResponseDto a nivel raíz y agrega campos empresariales.
/// Así Cobros sigue usando Id como PersonaId.
/// </summary>
public sealed class EmpresaResponseDto : IResourceResponse
{
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public byte[]? EmpresaRowVersion
    {
        get; set;
    }
    public Guid Id
    {
        get; set;
    }
    public TipoPersona TipoPersona
    {
        get; set;
    }
    public string TipoDocumento { get; set; } = string.Empty;
    public string NumeroDocumento { get; set; } = string.Empty;
    public string NombreDisplay { get; set; } = string.Empty;
    public string? Nombres
    {
        get; set;
    }
    public string? Apellidos
    {
        get; set;
    }
    public string? RazonSocial
    {
        get; set;
    }
    public string Email { get; set; } = string.Empty;
    public string? Telefono
    {
        get; set;
    }
    public string? Direccion
    {
        get; set;
    }
    public string? Ciudad
    {
        get; set;
    }
    public string? Departamento
    {
        get; set;
    }
    public string Pais { get; set; } = string.Empty;
    public bool Activo
    {
        get; set;
    }
    public DateTimeOffset FechaCreacionUtc
    {
        get; set;
    }

    public string? NombreComercial
    {
        get; set;
    }
    public string? RepresentanteLegal
    {
        get; set;
    }
    public string? ActividadEconomicaCiiu
    {
        get; set;
    }
    public string? MatriculaMercantil
    {
        get; set;
    }
    public string? DigitoVerificacion
    {
        get; set;
    }
}
