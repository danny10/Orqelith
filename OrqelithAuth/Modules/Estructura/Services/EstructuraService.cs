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

public sealed class EstructuraService(AuthDbContext db)
{
    public static bool TipoValido(string? tipo) => tipo is "sucursal" or "departamento" or "centro-costo";
    public static string NormalizarCodigo(string? codigo)
    {
        var value = codigo?.Trim().ToUpperInvariant();
        if (value is null || !Regex.IsMatch(value, @"\A[A-Z0-9][A-Z0-9_-]{0,39}\z", RegexOptions.CultureInvariant))
            throw new BusinessException("El código debe contener de 1 a 40 letras ASCII, números, guion o guion bajo.");
        return value;
    }
    private static string Texto(string? input, int min, int max, string campo)
    {
        var value = input?.Trim();
        if (value is null || value.Length < min || value.Length > max || value.Any(char.IsControl))
            throw new BusinessException($"{campo}: indica de {min} a {max} caracteres válidos.");
        return value;
    }
    private async Task VerificarOrganizacion(Guid organizacion, CancellationToken ct)
    {
        if (organizacion == Guid.Empty || !await db.Organizaciones.AnyAsync(o => o.Id == organizacion && o.Activa, ct))
            throw new ForbiddenAppException("La organización no está activa.");
    }
    private static UnidadDto Map(UnidadOrganizacional u) => new(u.Id, u.Tipo, u.Codigo, u.Nombre, u.Activa, u.Version);

    public async Task<UnidadesContextoDto> Listar(Guid organizacion, Guid contexto, string tipo, int pagina, CancellationToken ct, int size = 50)
    {
        if (!TipoValido(tipo) || pagina < 1 || pagina > 10000)
            throw new BusinessException("Tipo o página inválidos.");
        await VerificarOrganizacion(organizacion, ct);
        if (size is not (10 or 20 or 50 or 100))
            throw new BusinessException("Tamaño de página inválido.");
        var query = db.UnidadesOrganizacionales.AsNoTracking().Where(u => u.OrganizacionId == organizacion && u.Tipo == tipo);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.Codigo).ThenBy(u => u.Id).Skip((pagina - 1) * size).Take(size + 1).ToListAsync(ct);
        return new(organizacion, contexto, pagina, items.Count > size, items.Take(size).Select(Map).ToArray())
        {
            TamanoPagina = size,
            TotalRegistros = total
        };
    }
    public async Task<UnidadDto> Crear(Guid organizacion, Guid actor, CrearUnidadDto dto, string trace, CancellationToken ct)
    {
        if (actor == Guid.Empty || dto.OrganizacionId != organizacion)
            throw new ForbiddenAppException("Contexto inválido.");
        if (!TipoValido(dto.Tipo))
            throw new BusinessException("Tipo de unidad inválido.");
        var code = NormalizarCodigo(dto.Codigo);
        var name = Texto(dto.Nombre, 1, 180, "Nombre");
        var reason = Texto(dto.Motivo, 5, 500, "Motivo");
        await VerificarOrganizacion(organizacion, ct);
        var row = new UnidadOrganizacional
        {
            OrganizacionId = organizacion,
            Tipo = dto.Tipo,
            Codigo = code,
            Nombre = name
        };
        db.UnidadesOrganizacionales.Add(row);
        Audit(row, actor, "estructura.unidad.creada", null, reason, trace);
        await Save(ct);
        return Map(row);
    }
    public async Task<UnidadDto> Actualizar(Guid organizacion, Guid actor, Guid id, ActualizarUnidadDto dto, string trace, CancellationToken ct)
    {
        if (actor == Guid.Empty || dto.OrganizacionId != organizacion)
            throw new ForbiddenAppException("Contexto inválido.");
        var name = Texto(dto.Nombre, 1, 180, "Nombre");
        var reason = Texto(dto.Motivo, 5, 500, "Motivo");
        if (!dto.Activa.HasValue || dto.Version == Guid.Empty)
            throw new BusinessException("Estado o versión inválidos.");
        await VerificarOrganizacion(organizacion, ct);
        var row = await db.UnidadesOrganizacionales.SingleOrDefaultAsync(u => u.Id == id && u.OrganizacionId == organizacion, ct)
            ?? throw new NotFoundException("Unidad no encontrada.");
        if (row.Version != dto.Version)
            throw new ConflictException("La unidad cambió. Actualiza la consulta.");
        if (row.Nombre == name && row.Activa == dto.Activa.Value)
            return Map(row);
        var before = JsonSerializer.Serialize(new
        {
            nombre = row.Nombre,
            activa = row.Activa
        });
        row.Nombre = name;
        row.Activa = dto.Activa.Value;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = DateTimeOffset.UtcNow;
        Audit(row, actor, "estructura.unidad.actualizada", before, reason, trace);
        await Save(ct);
        return Map(row);
    }
    private void Audit(UnidadOrganizacional row, Guid actor, string action, string? before, string reason, string trace)
    {
        db.EventosAuditoria.Add(new AuditEvent
        {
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
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La unidad cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Number is 2601 or 2627)
        {
            throw new ConflictException("El código ya existe para este tipo de unidad en la organización.");
        }
    }
}
