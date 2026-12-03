using OrqelithAuth.Modules.Organizaciones.Services;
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

namespace OrqelithAuth.Modules.Auditoria.Mapper;

internal static class AdministrativeAuditMapper
{
    internal static AuditEvent Create(ClaimsPrincipal actor, Guid? org, string entity, Guid entityId, string action, object? before,
        object after, string trace, string? motivo = null, TimeProvider? clock = null)
    {
        static string Snapshot(object value)
        {
            var node = JsonSerializer.SerializeToNode(value)!.AsObject();
            node.Remove("RowVersion");
            return node.ToJsonString();
        }
        var oldJson = before is null ? null : Snapshot(before);
        var newJson = Snapshot(after);
        return new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            ActorId = actor.RequiredUserId(),
            OrganizacionId = org,
            Accion = action,
            Referencia = entityId.ToString(),
            Entidad = entity,
            EntidadId = entityId.ToString(),
            ValoresAnteriores = oldJson,
            ValoresNuevos = newJson,
            CamposModificados = OrganizacionDatos.Changed(oldJson, newJson),
            TransactionId = trace,
            Motivo = motivo
        };
    }
}
