using System;
using System.Collections.Generic;

namespace OrqelithAuth.Modules.Users.Dto;

public sealed record UsuarioDto(Guid Id, string NombreCompleto, string Email, bool Activo, IReadOnlyList<string> Roles);
