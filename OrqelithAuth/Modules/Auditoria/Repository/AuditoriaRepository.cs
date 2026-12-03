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

using OrqelithAuth.Modules.Auditoria.Dto;

namespace OrqelithAuth.Modules.Auditoria.Repository;

public sealed class AuditoriaRepository(AuthDbContext db)
{
    internal async Task<PagedResponseDto<AuditoriaItemDto>> AuditList(Guid? orgId, AuditoriaListRequestDto request, CancellationToken ct)
    {
        var (campo, asc) = ListRules.Validate(request, "creadautc", "creadaUtc", "accion");
        ListRules.Dates(request.DesdeUtc, request.HastaUtc);
        var accion = ListRules.Text(request.Accion, 90);
        var entidad = ListRules.Text(request.Entidad, 60);
        var query = db.EventosAuditoria.AsNoTracking().Where(a =>
            (!orgId.HasValue || a.OrganizacionId == orgId.Value) &&
            (!request.ActorId.HasValue || a.ActorId == request.ActorId.Value) &&
            (!request.DesdeUtc.HasValue || a.CreadaUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || a.CreadaUtc <= request.HastaUtc.Value));
        var actorName = ListRules.Text(request.ActorNombre, 180);
        if (actorName != null)
            query = query.Where(a => db.Users.Any(u => u.Id == a.ActorId && (u.NombreCompleto.Contains(actorName) || (u.Email != null && u.Email.Contains(actorName)))));
        if (accion is not null)
            query = query.Where(a => a.Accion.Contains(accion));
        if (entidad is not null)
            query = query.Where(a => a.Entidad == entidad);
        var total = await query.CountAsync(ct);
        var ordered = campo == "accion"
            ? (asc ? query.OrderBy(a => a.Accion) : query.OrderByDescending(a => a.Accion))
            : (asc ? query.OrderBy(a => a.CreadaUtc) : query.OrderByDescending(a => a.CreadaUtc));
        var registros = await (asc ? ordered.ThenBy(a => a.Id) : ordered.ThenByDescending(a => a.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(a => new
            {
                a.Id,
                a.ActorId,
                a.OrganizacionId,
                a.Accion,
                a.Referencia,
                a.CreadaUtc,
                a.Entidad,
                a.EntidadId,
                a.ValoresAnteriores,
                a.ValoresNuevos,
                a.CamposModificados,
                a.Motivo,
                a.TransactionId,
                ActorNombre = db.Users.Where(u => u.Id == a.ActorId).Select(u => u.NombreCompleto).FirstOrDefault(),
                OrganizacionNombre = db.Organizaciones.Where(o => o.Id == a.OrganizacionId).Select(o => o.Nombre).FirstOrDefault(),
                EntidadNombre = a.Entidad == "Usuario" || a.Entidad == "Membresia" || a.Entidad == "CuentaPersonal" ? db.Users.Where(u => u.Id.ToString() == a.EntidadId).Select(u => u.NombreCompleto).FirstOrDefault() :
                    a.Entidad == "Organizacion" ? db.Organizaciones.Where(o => o.Id == a.OrganizacionId).Select(o => o.Nombre).FirstOrDefault() :
                    a.Entidad == "UnidadOrganizacional" ? db.UnidadesOrganizacionales.Where(u => u.OrganizacionId == a.OrganizacionId && u.Id.ToString() == a.EntidadId).Select(u => u.Nombre).FirstOrDefault() :
                    a.Entidad == "SolicitudFlujo" ? db.SolicitudesFlujo.Where(u => u.OrganizacionId == a.OrganizacionId && u.Id.ToString() == a.EntidadId).Select(u => u.Titulo).FirstOrDefault() :
                    a.Entidad == "ReglaFlujo" ? db.ReglasFlujo.Where(u => u.OrganizacionId == a.OrganizacionId && u.Codigo == a.EntidadId).Select(u => u.Nombre).FirstOrDefault() :
                    a.Entidad == "OrganizacionModulo" || a.Entidad == "AsignacionSucursal" ? a.Referencia : null
            }).ToListAsync(ct);
        var items = registros.Select(a => new AuditoriaItemDto(a.Id, a.ActorId, a.OrganizacionId, a.Accion, a.Referencia,
            a.CreadaUtc, a.Entidad, a.EntidadId, a.ValoresAnteriores, a.ValoresNuevos, a.CamposModificados,
            a.Motivo, a.TransactionId, a.ActorNombre, a.OrganizacionNombre, a.EntidadNombre)).ToList();
        return PagedResponseDto<AuditoriaItemDto>.Create(request.Pagina, request.TamanoPagina, total, items);
    }
}
