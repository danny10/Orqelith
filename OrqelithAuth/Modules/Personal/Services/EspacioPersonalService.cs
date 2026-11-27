using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithAuth.Modules.Personal.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Personal.Services;

public sealed class EspacioPersonalService(AuthDbContext db)
{
    public static string NormalizarNombre(string? nombre)
    {
        var value = nombre?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 100 || value.Any(char.IsControl))
            throw new BusinessException("Indica un nombre válido de 1 a 100 caracteres.");
        return value;
    }

    private static EspacioPersonalDto Map(EspacioPersonal row) => new(row.Id, row.Nombre, row.Version);

    private async Task VerificarCuenta(Guid owner, CancellationToken ct)
    {
        if (owner == Guid.Empty || !await db.Users.AnyAsync(u => u.Id == owner && u.Activo &&
            !u.SuspendidoPorOrganizacion && !u.CambioContrasenaPendiente &&
            (u.EmailConfirmed || u.ActivacionAdministrativa), ct))
            throw new ForbiddenAppException("La cuenta no está habilitada.");
    }

    // Owner comes exclusively from the authenticated principal; there is no organization or arbitrary owner parameter in the API.
    public async Task<MiEspacioDto> Consultar(Guid owner, CancellationToken ct)
    {
        await VerificarCuenta(owner, ct);
        var row = await db.EspaciosPersonales.AsNoTracking().SingleOrDefaultAsync(x => x.UsuarioId == owner, ct);
        return new(owner, row is null ? null : Map(row));
    }

    public async Task<MiEspacioDto> Crear(Guid owner, CrearEspacioDto dto, CancellationToken ct)
    {
        var nombre = NormalizarNombre(dto.Nombre);
        await VerificarCuenta(owner, ct);
        if (await db.EspaciosPersonales.AnyAsync(x => x.UsuarioId == owner, ct))
            throw new ConflictException("Ya tienes un espacio personal. Actualiza la consulta.");
        var row = new EspacioPersonal
        {
            UsuarioId = owner,
            Nombre = nombre
        };
        db.EspaciosPersonales.Add(row);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Number is 2601 or 2627)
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
        var row = await db.EspaciosPersonales.SingleOrDefaultAsync(x => x.UsuarioId == owner, ct)
            ?? throw new NotFoundException("No tienes un espacio personal.");
        if (row.Version != dto.Version)
            throw new ConflictException("El espacio cambió. Actualiza la consulta.");
        if (row.Nombre == nombre)
            return new(owner, Map(row));
        row.Nombre = nombre;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = DateTimeOffset.UtcNow;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("El espacio cambió. Actualiza la consulta.");
        }
        return new(owner, Map(row));
    }
}
