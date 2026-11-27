using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Modulos.Dto;

public sealed record AccionModuloDto(string Codigo, string Nombre, bool Autorizada, bool Disponible);

public sealed record ModuloCatalogoDto(string Codigo, string Dominio, string Nombre, string Descripcion,
    string Estado, bool PuedeConsultar, bool PuedeModificar, bool AdmiteConfiguracion, bool AdmiteAltas, Guid? Version, IReadOnlyList<string> Dependencias, IReadOnlyList<AccionModuloDto> Acciones);

public sealed record ModulosContextoDto(Guid OrganizacionId, Guid ContextoId, bool PuedeVerPlanificacion,
    IReadOnlyList<ModuloCatalogoDto> Modulos, bool PuedeConfigurar);

// The organization and context in the body are only stale-request guards; the JWT selects the tenant.
public sealed record CambiarAdmisionDto(Guid OrganizacionId, Guid ContextoId,
    [param: Required] bool? AdmiteAltas, Guid? Version,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);
