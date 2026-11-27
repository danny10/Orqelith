using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Entities;
using BusinessRoles = OrqelithCommon.Constants.Roles;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Estructura.Services;

// An assignment is an additional scope check, never a grant of a business permission.
public sealed class AsignacionSucursalService(AuthDbContext db)
{
    private async Task<UnidadOrganizacional> Sucursal(Guid org, Guid sucursal, CancellationToken ct)
    {
        if (org == Guid.Empty || !await db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa, ct))
            throw new ForbiddenAppException("La organización no está activa.");
        return await db.UnidadesOrganizacionales.AsNoTracking().SingleOrDefaultAsync(u =>
            u.OrganizacionId == org && u.Id == sucursal && u.Tipo == "sucursal", ct)
            ?? throw new NotFoundException("Sucursal no encontrada.");
    }

    public static bool RolAsignable(string? rol) => rol is BusinessRoles.Operador or BusinessRoles.Consulta;

    public async Task<AsignacionesSucursalDto> Listar(Guid org, Guid ctx, Guid sucursal, int pagina, CancellationToken ct, int size = 25)
    {
        if (ctx == Guid.Empty || pagina < 1 || pagina > 10000)
            throw new BusinessException("Contexto o página inválidos.");
        var branch = await Sucursal(org, sucursal, ct);
        if (size is not (10 or 20 or 25 or 50 or 100))
            throw new BusinessException("Tamaño de página inválido.");
        var query = db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org);
        var total = await query.CountAsync(ct);
        var miembros = await query
            .OrderBy(m => m.Usuario.NombreCompleto).ThenBy(m => m.UsuarioId)
            .Skip((pagina - 1) * size).Take(size + 1)
            .Select(m => new
            {
                m.UsuarioId,
                Nombre = m.Usuario.NombreCompleto,
                m.Rol,
                Elegible = m.Activa && m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion &&
                    !m.Usuario.CambioContrasenaPendiente && (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa)
            })
            .ToListAsync(ct);
        var ids = miembros.Take(size).Select(m => m.UsuarioId).ToArray();
        var grants = await db.AsignacionesSucursal.AsNoTracking().Where(x => x.OrganizacionId == org &&
            x.SucursalId == sucursal && ids.Contains(x.UsuarioId)).ToDictionaryAsync(x => x.UsuarioId, ct);
        var result = miembros.Take(size).Select(m =>
        {
            grants.TryGetValue(m.UsuarioId, out var grant);
            return new MiembroSucursalDto(m.UsuarioId, m.Nombre, m.Rol, m.Elegible && RolAsignable(m.Rol),
                grant?.Activa ?? false, grant?.Version);
        }).ToArray();
        return new(org, ctx, sucursal, branch.Nombre, branch.Activa, pagina, miembros.Count > size, result)
        {
            TamanoPagina = size,
            TotalRegistros = total
        };
    }

    public async Task Cambiar(Guid org, Guid actor, Guid sucursal, Guid usuario, CambiarAsignacionSucursalDto dto,
        string trace, CancellationToken ct)
    {
        if (actor == Guid.Empty || usuario == Guid.Empty || org != dto.OrganizacionId || dto.ContextoId == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        var reason = dto.Motivo?.Trim();
        if (!dto.Activa.HasValue || reason is null || reason.Length < 5 || reason.Length > 500 || reason.Any(char.IsControl))
            throw new BusinessException("Indica el estado y un motivo válido de 5 a 500 caracteres.");
        var branch = await Sucursal(org, sucursal, ct);
        var member = await db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org && m.UsuarioId == usuario)
            .Select(m => new
            {
                m.Rol,
                Elegible = m.Activa && m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion &&
                !m.Usuario.CambioContrasenaPendiente && (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa)
            })
            .SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Membresía no encontrada.");
        // Revoking a persisted assignment remains possible even if a member or branch became inactive.
        if (dto.Activa.Value && (!branch.Activa || !member.Elegible || !RolAsignable(member.Rol)))
            throw new ConflictException("La sucursal o la membresía no admite asignaciones activas.");
        var row = await db.AsignacionesSucursal.SingleOrDefaultAsync(x => x.OrganizacionId == org &&
            x.SucursalId == sucursal && x.UsuarioId == usuario, ct);
        if (row?.Version != dto.Version)
            throw new ConflictException("La asignación cambió. Actualiza la consulta.");
        var before = row?.Activa ?? false;
        if (before == dto.Activa.Value)
            return;
        if (row is null)
        {
            row = new AsignacionSucursal
            {
                OrganizacionId = org,
                SucursalId = sucursal,
                UsuarioId = usuario
            };
            db.AsignacionesSucursal.Add(row);
        }
        row.Activa = dto.Activa.Value;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = DateTimeOffset.UtcNow;
        db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = actor,
            OrganizacionId = org,
            Accion = "estructura.sucursal.asignacion.actualizada",
            Entidad = "AsignacionSucursal",
            EntidadId = $"{sucursal:D}/{usuario:D}",
            Referencia = branch.Codigo,
            ValoresAnteriores = JsonSerializer.Serialize(new { activa = before }),
            ValoresNuevos = JsonSerializer.Serialize(new { activa = row.Activa }),
            CamposModificados = "activa",
            Motivo = reason,
            TransactionId = trace
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La asignación cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Number is 2601 or 2627)
        {
            throw new ConflictException("La asignación cambió. Actualiza la consulta.");
        }
    }

    // Shared live predicate: listing and authorization cannot diverge.
    private IQueryable<UnidadOrganizacional> SucursalesVigentes(Guid org, Guid usuario) =>
        db.UnidadesOrganizacionales.AsNoTracking().Where(u => u.OrganizacionId == org &&
            u.Tipo == "sucursal" && u.Activa &&
            db.AsignacionesSucursal.Any(a => a.OrganizacionId == org && a.UsuarioId == usuario &&
                a.SucursalId == u.Id && a.Activa) &&
            db.Membresias.Any(m => m.OrganizacionId == org && m.UsuarioId == usuario && m.Activa && m.Organizacion.Activa &&
                (m.Rol == BusinessRoles.Operador || m.Rol == BusinessRoles.Consulta) && m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion &&
                !m.Usuario.CambioContrasenaPendiente && (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa)));

    public Task<bool> TieneAsignacionVigente(Guid org, Guid usuario, Guid sucursal, CancellationToken ct) =>
        SucursalesVigentes(org, usuario).AnyAsync(u => u.Id == sucursal, ct);

    public async Task<SucursalesPropiasDto> ListarPropias(Guid org, Guid ctx, Guid usuario, int pagina, CancellationToken ct, int size = 25)
    {
        if (org == Guid.Empty || ctx == Guid.Empty || usuario == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        if (pagina < 1 || pagina > 10000)
            throw new BusinessException("Página inválida.");
        if (size is not (10 or 20 or 25 or 50 or 100))
            throw new BusinessException("Tamaño de página inválido.");
        var query = SucursalesVigentes(org, usuario);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(u => u.Codigo).ThenBy(u => u.Id)
            .Skip((pagina - 1) * size).Take(size + 1)
            .Select(u => new SucursalPropiaDto(u.Id, u.Codigo, u.Nombre)).ToListAsync(ct);
        return new(org, ctx, pagina, rows.Count > size, rows.Take(size).ToArray())
        {
            TamanoPagina = size,
            TotalRegistros = total
        };
    }
}
