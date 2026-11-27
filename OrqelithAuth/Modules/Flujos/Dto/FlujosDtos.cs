using System;
using System.Collections.Generic;

namespace OrqelithAuth.Modules.Flujos.Dto;

public sealed record ReglaDto(string Codigo, string Nombre, Guid ResponsableId, bool Activa, Guid Version, string? ResponsableNombre = null, Guid? SegundoResponsableId = null, string? SegundoResponsableNombre = null);
public sealed record ResponsableDto(Guid UsuarioId, string Nombre, string Rol);
public sealed record SolicitudDto(Guid Id, string ReglaCodigo, Guid ReglaVersion, string ReglaNombre, string Titulo, string Motivo, string? MotivoResolucion,
    Guid SolicitanteId, Guid ResponsableId, string Estado, Guid Version, DateTimeOffset CreadaUtc,
    DateTimeOffset? ResueltaUtc, Guid? ResueltaPor, string? SolicitanteNombre = null, string? ResponsableNombre = null, Guid? SiguienteResponsableId = null, Guid? PrimerAprobadorId = null);
public sealed record PaginaFlujoDto<T>(Guid OrganizacionId, Guid ContextoId, int Pagina, bool HayMas, IReadOnlyList<T> Items, bool? AdmiteSolicitudes = null)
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
public sealed record GuardarReglaDto(Guid OrganizacionId, Guid ContextoId, string Codigo, string Nombre,
    Guid ResponsableId, bool? Activa, Guid? Version, string Motivo, Guid? SegundoResponsableId = null);
public sealed record CrearSolicitudDto(Guid OrganizacionId, Guid ContextoId, Guid Id, string ReglaCodigo,
    Guid ReglaVersion, string Titulo, string Motivo, Guid? OrigenSolicitudId = null, Guid? OrigenVersion = null);
public sealed record ResolverSolicitudDto(Guid OrganizacionId, Guid ContextoId, Guid Version, string Accion, string Motivo, Guid? ResponsableId);
