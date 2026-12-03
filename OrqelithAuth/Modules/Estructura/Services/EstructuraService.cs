using OrqelithCommon.Helpers;
using OrqelithAuth.Modules.Estructura.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Estructura.Services;

public sealed class EstructuraService(EstructuraRepository repository, TimeProvider? clock = null) : IEstructuraService
{
    public static bool TipoValido(string? tipo) => tipo is "sucursal" or "departamento" or "centro-costo";
    private static string Texto(string? input, int min, int max, string campo)
    {
        var value = input?.Trim();
        if (value is null || value.Length < min || value.Length > max || value.Any(char.IsControl))
            throw new BusinessException($"{campo}: indica de {min} a {max} caracteres válidos.");
        return value;
    }
    private async Task VerificarOrganizacion(Guid organizacion, CancellationToken ct)
    {
        if (organizacion == Guid.Empty || !await repository.ActiveAsync(organizacion, ct))
            throw new ForbiddenAppException("La organización no está activa.");
    }
    private static UnidadDto Map(UnidadOrganizacional u) => new(u.Id, u.Tipo, u.Codigo, u.Nombre, u.Activa, u.Version);

    public async Task<UnidadesContextoDto> Listar(Guid organizacion, Guid contexto, string tipo, int pagina, CancellationToken ct, int size = 50, Guid? id = null, string? busqueda = null, bool? active = null, bool paginated = true)
    {
        if (!TipoValido(tipo) || pagina < 1 || pagina > 10000)
            throw new BusinessException("Tipo o página inválidos.");
        await VerificarOrganizacion(organizacion, ct);
        if (size is not (10 or 20 or 50 or 100))
            throw new BusinessException("Tamaño de página inválido.");
        var (total, items) = await repository.PageAsync(organizacion, tipo, pagina, size, ct, id, OrqelithCommon.Dto.ListRules.Text(busqueda, 180), active, paginated);
        return new(organizacion, contexto, pagina, items.Count > size, items.Take(size).Select(Map).ToArray())
        {
            TamanoPagina = size,
            TotalRegistros = total
        };
    }
    public async Task<IReadOnlyList<UnidadDto>> GetAsync(Guid organizacion, Guid contexto, UnitsListDto request, CancellationToken ct) =>
        (await Listar(organizacion, contexto, request.Tipo, 1, ct, 100, request.Id, request.Busqueda, request.Activa, paginated: false)).Unidades;
    public async Task<UnidadDto> Crear(Guid organizacion, Guid actor, CrearUnidadDto dto, string trace, CancellationToken ct)
    {
        if (actor == Guid.Empty || dto.OrganizacionId != organizacion)
            throw new ForbiddenAppException("Contexto inválido.");
        if (!TipoValido(dto.Tipo))
            throw new BusinessException("Tipo de unidad inválido.");
        var code = OrqelithCommon.Helpers.CodeNormalizer.Normalize(dto.Codigo);
        var name = Texto(dto.Nombre, 1, 180, "Nombre");
        var reason = Texto(dto.Motivo, 5, 500, "Motivo");
        await VerificarOrganizacion(organizacion, ct);
        var row = new UnidadOrganizacional
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            OrganizacionId = organizacion,
            Tipo = dto.Tipo,
            Codigo = code,
            Nombre = name
        };
        repository.Add(row);
        Audit(row, actor, "estructura.unidad.creada", null, reason, trace);
        await Save(ct);
        return Map(row);
    }
    public async Task<UnidadDto> Actualizar(Guid organizacion, Guid actor, Guid id, ActualizarUnidadDto dto, string trace, CancellationToken ct)
    {
        if (actor == Guid.Empty || dto.OrganizacionId != organizacion)
            throw new ForbiddenAppException("Contexto inválido.");
        var reason = Texto(dto.Motivo, 5, 500, "Motivo");
        if (dto.Version == Guid.Empty || (!dto.HasNombre() && !dto.HasActiva()) || (dto.HasActiva() && !dto.Activa.HasValue))
            throw new BusinessException("Estado o versión inválidos.");
        await VerificarOrganizacion(organizacion, ct);
        var row = await repository.FindTrackedAsync(organizacion, id, ct)
            ?? throw new NotFoundException("Unidad no encontrada.");
        if (row.Version != dto.Version)
            throw new ConflictException("La unidad cambió. Actualiza la consulta.");
        var name = dto.HasNombre() ? Texto(dto.Nombre, 1, 180, "Nombre") : row.Nombre;
        var active = dto.HasActiva() ? dto.Activa!.Value : row.Activa;
        if (row.Nombre == name && row.Activa == active)
            return Map(row);
        var before = JsonSerializer.Serialize(new
        {
            nombre = row.Nombre,
            activa = row.Activa
        });
        row.Nombre = name;
        row.Activa = active;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
        Audit(row, actor, "estructura.unidad.actualizada", before, reason, trace);
        await Save(ct);
        return Map(row);
    }
    private void Audit(UnidadOrganizacional row, Guid actor, string action, string? before, string reason, string trace)
    {
        repository.AddAudit(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            ActorId = actor,
            OrganizacionId = row.OrganizacionId,
            Accion = action,
            Entidad = "UnidadOrganizacional",
            EntidadId = row.Id.ToString(),
            Referencia = row.Codigo,
            ValoresAnteriores = before,
            ValoresNuevos = JsonSerializer.Serialize(new
            {
                tipo = row.Tipo,
                codigo = row.Codigo,
                nombre = row.Nombre,
                activa = row.Activa
            }),
            Motivo = reason,
            TransactionId = trace,
            CamposModificados = before is null ? "tipo,codigo,nombre,activa" : "nombre,activa"
        });
    }
    private async Task Save(CancellationToken ct)
    {
        // One atomic SaveChanges for the entity and audit. SQL enforces uniqueness under concurrent requests.
        try
        {
            await repository.SaveAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La unidad cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("El código ya existe para este tipo de unidad en la organización.");
        }
    }
}
