using OrqelithCommon.Helpers;
using OrqelithAuth.Modules.Asignaciones.Repository;
using System;
using System.Collections.Generic;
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
public sealed class AsignacionSucursalService(AsignacionSucursalRepository repository, TimeProvider? clock = null) : IAsignacionSucursalService
{
    private async Task<UnidadOrganizacional> Sucursal(Guid org, Guid sucursal, CancellationToken ct)
    {
        if (org == Guid.Empty || !await repository.ActiveAsync(org, ct))
            throw new ForbiddenAppException("La organización no está activa.");
        return await repository.BranchAsync(org, sucursal, ct)
            ?? throw new NotFoundException("Sucursal no encontrada.");
    }

    public static bool RolAsignable(string? rol) => rol is BusinessRoles.Operador or BusinessRoles.Consulta;

    public async Task<AsignacionesSucursalDto> Listar(Guid org, Guid ctx, Guid sucursal, int pagina, CancellationToken ct, int size = 25, Guid? id = null, string? busqueda = null, bool paginated = true)
    {
        if (ctx == Guid.Empty || pagina < 1 || pagina > 10000)
            throw new BusinessException("Contexto o página inválidos.");
        var branch = await Sucursal(org, sucursal, ct);
        if (size is not (10 or 20 or 25 or 50 or 100))
            throw new BusinessException("Tamaño de página inválido.");
        var (total, miembros, grants) = await repository.PageAsync(org, sucursal, pagina, size, ct, id, OrqelithCommon.Dto.ListRules.Text(busqueda, 180), paginated);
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

    public async Task<IReadOnlyList<MiembroSucursalDto>> GetAsync(Guid org, Guid ctx, Guid sucursal, AssignmentsListDto request, CancellationToken ct) =>
        (await Listar(org, ctx, sucursal, 1, ct, 100, request.Id, request.Busqueda, paginated: false)).Miembros;

    public async Task<IReadOnlyList<SucursalPropiaDto>> GetOwnAsync(Guid org, Guid ctx, Guid user, AssignmentsListDto request, CancellationToken ct) =>
        (await ListarPropias(org, ctx, user, 1, ct, 100, request.Id, request.Busqueda, paginated: false)).Sucursales;

    public async Task Cambiar(Guid org, Guid actor, Guid sucursal, Guid usuario, CambiarAsignacionSucursalDto dto,
        string trace, CancellationToken ct)
    {
        if (actor == Guid.Empty || usuario == Guid.Empty || org != dto.OrganizacionId || dto.ContextoId == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        var reason = dto.Motivo?.Trim();
        if (!dto.Activa.HasValue || reason is null || reason.Length < 5 || reason.Length > 500 || reason.Any(char.IsControl))
            throw new BusinessException("Indica el estado y un motivo válido de 5 a 500 caracteres.");
        var branch = await Sucursal(org, sucursal, ct);
        var member = await repository.MemberAsync(org, usuario, ct) ?? throw new NotFoundException("Membresía no encontrada.");
        // Revoking a persisted assignment remains possible even if a member or branch became inactive.
        if (dto.Activa.Value && (!branch.Activa || !member.Elegible || !RolAsignable(member.Rol)))
            throw new ConflictException("La sucursal o la membresía no admite asignaciones activas.");
        var row = await repository.FindAsync(org, sucursal, usuario, ct);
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
            repository.Add(row);
        }
        row.Activa = dto.Activa.Value;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
        repository.AddAudit(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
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
            await repository.SaveAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La asignación cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("La asignación cambió. Actualiza la consulta.");
        }
    }

    public Task<bool> TieneAsignacionVigente(Guid org, Guid usuario, Guid sucursal, CancellationToken ct) => repository.TieneAsignacionVigente(org, usuario, sucursal, ct);

    public async Task<SucursalesPropiasDto> ListarPropias(Guid org, Guid ctx, Guid usuario, int pagina, CancellationToken ct, int size = 25, Guid? id = null, string? busqueda = null, bool paginated = true)
    {
        if (org == Guid.Empty || ctx == Guid.Empty || usuario == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        if (pagina < 1 || pagina > 10000)
            throw new BusinessException("Página inválida.");
        if (size is not (10 or 20 or 25 or 50 or 100))
            throw new BusinessException("Tamaño de página inválido.");
        var (total, rows) = await repository.OwnPageAsync(org, usuario, pagina, size, ct, id, OrqelithCommon.Dto.ListRules.Text(busqueda, 180), paginated);
        return new(org, ctx, pagina, rows.Count > size, rows.Take(size).ToArray())
        {
            TamanoPagina = size,
            TotalRegistros = total
        };
    }
}
