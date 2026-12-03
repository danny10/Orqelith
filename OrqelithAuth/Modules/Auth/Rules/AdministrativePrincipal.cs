using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.Personal.Dto;
using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Auth.Rules;

internal static class AdministrativePrincipal
{
    internal static bool Global(ClaimsPrincipal actor) => actor.IsInRole(CompanyRoles.AdministradorGlobal);
    internal static Guid? Context(ClaimsPrincipal actor) => Guid.TryParse(actor.FindFirst("org_id")?.Value, out var id) ? id : null;
    internal static bool Mfa(ClaimsPrincipal actor) => actor.HasClaim("amr", "mfa"); // token ya validado por Auth
    internal static void GlobalOnly(ClaimsPrincipal actor)
    {
        if (!Global(actor) || !Mfa(actor))
            throw new ForbiddenAppException("Acción reservada al Administrador Global con MFA.");
    }
}
