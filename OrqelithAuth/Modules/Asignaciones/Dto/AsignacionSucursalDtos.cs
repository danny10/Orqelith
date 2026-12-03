using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Estructura.Dto;

public sealed record MiembroSucursalDto(Guid UsuarioId, string Nombre, string Rol, bool Elegible,
    bool Asignada, Guid? Version);
public sealed record AsignacionesSucursalDto(Guid OrganizacionId, Guid ContextoId, Guid SucursalId,
    string Sucursal, bool SucursalActiva, int Pagina, bool HayMas, IReadOnlyList<MiembroSucursalDto> Miembros)
{
    public int TamanoPagina
    {
        get; init;
    }
    public int TotalRegistros
    {
        get; init;
    }
    public int TotalPaginas => TamanoPagina > 0 ? (int)Math.Ceiling((double)TotalRegistros / TamanoPagina) : 0;
}
public sealed record CambiarAsignacionSucursalDto(Guid OrganizacionId, Guid ContextoId, Guid? Version,
    [param: Required] bool? Activa,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);

public sealed record SucursalPropiaDto(Guid Id, string Codigo, string Nombre);
public sealed record SucursalesPropiasDto(Guid OrganizacionId, Guid ContextoId, int Pagina, bool HayMas,
    IReadOnlyList<SucursalPropiaDto> Sucursales)
{
    public int TamanoPagina
    {
        get; init;
    }
    public int TotalRegistros
    {
        get; init;
    }
    public int TotalPaginas => TamanoPagina > 0 ? (int)Math.Ceiling((double)TotalRegistros / TamanoPagina) : 0;
}
