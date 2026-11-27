using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Estructura.Dto;

public sealed record UnidadDto(Guid Id, string Tipo, string Codigo, string Nombre, bool Activa, Guid Version);
public sealed record UnidadesContextoDto(Guid OrganizacionId, Guid ContextoId, int Pagina, bool HayMas, IReadOnlyList<UnidadDto> Unidades)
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
public sealed record CrearUnidadDto(Guid OrganizacionId, Guid ContextoId,
    [param: Required, StringLength(24)] string Tipo,
    [param: Required, StringLength(40)] string Codigo,
    [param: Required, StringLength(180)] string Nombre,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);
public sealed record ActualizarUnidadDto(Guid OrganizacionId, Guid ContextoId, Guid Version,
    [param: Required, StringLength(180)] string Nombre,
    [param: Required] bool? Activa,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);
