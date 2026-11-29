using System;
using System.ComponentModel.DataAnnotations;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Organizaciones.Dto;

public sealed class OrganizacionesListRequestDto : ListRequestDto
{
    public OrganizacionesListRequestDto() => OrdenDireccion = "asc";
    // Optional bounded lookup of explicit selections, restricted to the existing global listing.
    [MinLength(1), MaxLength(PageBounds.MaximumSize)]
    public Guid[]? Ids
    {
        get; set;
    }
    public string? Nombre
    {
        get; set;
    }
    public bool? Activa
    {
        get; set;
    }
    public string? Busqueda
    {
        get; set;
    }
    public string? Pais
    {
        get; set;
    }
    public string? Ciudad
    {
        get; set;
    }
    public string? Moneda
    {
        get; set;
    }
    public string? TipoIdentificacion
    {
        get; set;
    }
}
public sealed class MisOrganizacionesListRequestDto : ListRequestDto
{
    public MisOrganizacionesListRequestDto() => OrdenDireccion = "asc";
    public string? Nombre
    {
        get; set;
    }
    public string? Rol
    {
        get; set;
    }
}
