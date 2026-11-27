using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
namespace OrqelithAuth.Modules.Auth.Services;

internal static class AccountSecurityLock
{
    internal static async Task AcquireAsync(AuthDbContext db, string normalizedEmail)
    {
        var resource = "Orqelith.Login." + JwtFunctions.Hash(normalizedEmail);
        await db.Database.ExecuteSqlInterpolatedAsync($@"
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
            IF @result < 0 THROW 51001, 'Account security lock unavailable.', 1;");
    }
}
