using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OrqelithAuth.Modules.Organizaciones.Dto;

namespace OrqelithAuth.Modules.Personal.Dto;

[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed record AltaCuentaPersonalDto([param: Required] AltaUsuarioOrganizacionDto Usuario,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);
[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed record EstadoCuentaPersonalDto([param: Required] bool? Activo, [param: Required] string Version,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);
public sealed record CuentaPersonalItem(Guid UsuarioId, string NombreCompleto, string? Email, bool Activo,
    bool CambioContrasenaPendiente, string? Version);
