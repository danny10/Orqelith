using OrqelithCommon.Helpers;
using OrqelithAuth.Modules.Modulos.Repository;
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
using OrqelithAuth.Modules.Modulos.Entities;
using OrqelithAuth.Modules.Modulos.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Modulos.Services;

public sealed record ModuleAdmissionState(bool AdmiteAltas, Guid? Version)
{
    public static ModuleAdmissionState Default { get; } = new(true, null);
}

public interface IModuleConfiguration
{
    Task<IReadOnlyDictionary<string, ModuleAdmissionState>> ReadAsync(Guid organization, CancellationToken ct, string? code = null);
    Task SetAsync(Guid organization, Guid actor, string code, CambiarAdmisionDto dto, string trace, CancellationToken ct);
}

public sealed class ModuleConfiguration(ModuleConfigurationRepository repository, TimeProvider? clock = null) : IModuleConfiguration
{
    public async Task<IReadOnlyDictionary<string, ModuleAdmissionState>> ReadAsync(Guid organization, CancellationToken ct, string? code = null)
    {
        var rows = await repository.ReadAsync(organization, ct, code);
        return rows.ToDictionary(x => x.ModuloCodigo, x => new ModuleAdmissionState(x.AdmiteAltas, x.Version), StringComparer.Ordinal);
    }

    public async Task SetAsync(Guid organization, Guid actor, string code, CambiarAdmisionDto dto, string trace, CancellationToken ct)
    {
        if (!ModuleCatalog.SupportsAdmission(code))
            throw new BusinessException("El módulo no admite esta configuración.");
        var reason = dto.Motivo?.Trim();
        if (reason is null || reason.Length < 5 || reason.Length > 500 || !dto.AdmiteAltas.HasValue)
            throw new BusinessException("Indica el estado y un motivo de 5 a 500 caracteres.");
        if (organization == Guid.Empty || actor == Guid.Empty || organization != dto.OrganizacionId)
            throw new ForbiddenAppException("El contexto de la operación no coincide.");
        if (!await repository.ActiveAsync(organization, ct))
            throw new ForbiddenAppException("La organización no está activa.");
        var row = await repository.FindAsync(organization, code, ct);
        var before = row is null ? ModuleAdmissionState.Default : new ModuleAdmissionState(row.AdmiteAltas, row.Version);
        if (before.Version != dto.Version)
            throw new ConflictException("La configuración cambió. Actualiza la consulta.");
        if (before.AdmiteAltas == dto.AdmiteAltas.Value)
            return;
        if (row is null)
        {
            row = new OrganizacionModulo
            {
                OrganizacionId = organization,
                ModuloCodigo = code
            };
            repository.Add(row);
        }
        row.AdmiteAltas = dto.AdmiteAltas.Value;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
        repository.AddAudit(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            ActorId = actor,
            OrganizacionId = organization,
            Accion = "modulo.admision.actualizada",
            Entidad = "OrganizacionModulo",
            EntidadId = code,
            Referencia = code,
            ValoresAnteriores = JsonSerializer.Serialize(new { admiteAltas = before.AdmiteAltas }),
            ValoresNuevos = JsonSerializer.Serialize(new { admiteAltas = row.AdmiteAltas }),
            CamposModificados = "admiteAltas",
            Motivo = reason,
            TransactionId = trace
        });
        // One SaveChanges: the state and audit commit together; conflicts do not leave an audit entry.
        try
        {
            await repository.SaveAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La configuración cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("La configuración cambió. Actualiza la consulta.");
        }
    }
}
