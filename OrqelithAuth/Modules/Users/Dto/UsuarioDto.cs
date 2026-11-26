using System;
using System.Collections.Generic;

namespace OrqelithAuth.Modules.Users.Dto;

public sealed record UsuarioDto(Guid Id, string NombreCompleto, string Email, bool Activo, IReadOnlyList<string> Roles, bool EmailConfirmado = false, bool MfaHabilitado = false, DatosPersonalesDto? DatosPersonales = null);
