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
using static OrqelithAuth.Modules.Auth.Rules.AdministrativePrincipal;
using OrqelithAuth.Modules.Auditoria.Mapper;
using OrqelithAuth.Modules.Auditoria.Repository;
using OrqelithAuth.Modules.Auditoria.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;

namespace OrqelithAuth.Modules.Auditoria.Services;

public sealed class AuditoriaService(AuditoriaRepository repository, OrganizacionesService organizations) : IAuditoriaService
{
    public async Task<PagedResponseDto<AuditoriaItemDto>> List(Guid? org, AuditoriaListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        if (org.HasValue)
            await organizations.AuthorizeAudit(org.Value, actor, ct);
        return await repository.AuditList(org, request, ct);
    }
}
