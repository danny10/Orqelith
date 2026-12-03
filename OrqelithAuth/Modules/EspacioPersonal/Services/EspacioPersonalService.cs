using OrqelithCommon.Helpers;
using OrqelithAuth.Modules.EspacioPersonal.Repository;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Personal.Dto;
using PersonalSpaceEntity = global::OrqelithAuth.Modules.Personal.Entities.EspacioPersonal;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Personal.Services;

public sealed class EspacioPersonalService(EspacioPersonalRepository repository, TimeProvider? clock = null) : IEspacioPersonalService
{
    public static string NormalizarNombre(string? nombre)
    {
        var value = nombre?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 100 || value.Any(char.IsControl))
            throw new BusinessException("Indica un nombre válido de 1 a 100 caracteres.");
        return value;
    }

    private static EspacioPersonalDto Map(PersonalSpaceEntity row) => new(row.Id, row.Nombre, row.Version);

    private async Task VerificarCuenta(Guid owner, CancellationToken ct)
    {
        if (owner == Guid.Empty || !await repository.EnabledAsync(owner, ct))
            throw new ForbiddenAppException("La cuenta no está habilitada.");
    }

    // Owner comes exclusively from the authenticated principal; there is no organization or arbitrary owner parameter in the API.
    public async Task<MiEspacioDto> Consultar(Guid owner, CancellationToken ct)
    {
        await VerificarCuenta(owner, ct);
        var row = await repository.FindAsync(owner, false, ct);
        return new(owner, row is null ? null : Map(row));
    }

    public async Task<MiEspacioDto> Crear(Guid owner, CrearEspacioDto dto, CancellationToken ct)
    {
        var nombre = NormalizarNombre(dto.Nombre);
        await VerificarCuenta(owner, ct);
        if (await repository.ExistsAsync(owner, ct))
            throw new ConflictException("Ya tienes un espacio personal. Actualiza la consulta.");
        var row = new PersonalSpaceEntity
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            UsuarioId = owner,
            Nombre = nombre
        };
        repository.Add(row);
        try
        {
            await repository.SaveAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("Ya tienes un espacio personal. Actualiza la consulta.");
        }
        return new(owner, Map(row));
    }

    public async Task<MiEspacioDto> Actualizar(Guid owner, ActualizarEspacioDto dto, CancellationToken ct)
    {
        var nombre = NormalizarNombre(dto.Nombre);
        if (dto.Version == Guid.Empty)
            throw new BusinessException("Versión inválida.");
        await VerificarCuenta(owner, ct);
        var row = await repository.FindAsync(owner, true, ct)
            ?? throw new NotFoundException("No tienes un espacio personal.");
        if (row.Version != dto.Version)
            throw new ConflictException("El espacio cambió. Actualiza la consulta.");
        if (row.Nombre == nombre)
            return new(owner, Map(row));
        row.Nombre = nombre;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
        try
        {
            await repository.SaveAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("El espacio cambió. Actualiza la consulta.");
        }
        return new(owner, Map(row));
    }
}
