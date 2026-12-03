using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Helpers;

namespace OrqelithAuth.Core;

internal static class AdministrativeSave
{
    internal static async Task ExecuteAsync(Func<CancellationToken, Task<int>> save, CancellationToken ct)
    {
        try
        {
            await save(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Los datos cambiaron. Actualiza la información e inténtalo nuevamente.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException s && SqlServerErrorCodes.IsUniqueViolation(s.Number))
        {
            throw new ConflictException("Existe un registro con la misma identificación o asociación.");
        }
    }
}
