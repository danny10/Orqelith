using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Auth.Services;

// Offline commands are never mapped as endpoints. Dispatch precedes app.Run and hosted services.
public static class AuthOfflineCommands
{
    public static async Task<bool> RunIfRequestedAsync(WebApplication app, string[] args, string connection)
    {
        if (args.Contains("--protect-mfa-secrets", StringComparer.OrdinalIgnoreCase) ||
            args.Contains("--verify-mfa-secrets", StringComparer.OrdinalIgnoreCase))
            await ProtectMfaAsync(app, args, connection);
        else if (args.Contains("--dev-confirm-email", StringComparer.OrdinalIgnoreCase))
            await ConfirmEmailAsync(app);
        else if (args.Contains("--bootstrap-global", StringComparer.OrdinalIgnoreCase))
            await BootstrapGlobalAsync(app);
        else
            return false;
        return true;
    }

    private static async Task ProtectMfaAsync(WebApplication app, string[] args, string connection)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Comando MFA solo permitido en Development.");
        var apply = args.Contains("--protect-mfa-secrets", StringComparer.OrdinalIgnoreCase);
        var expected = Environment.GetEnvironmentVariable("ORQ_MFA_MIGRATION_DATABASE");
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var migrationConnection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection);
        var migrationHost = migrationConnection.DataSource.Trim().ToLowerInvariant();
        var isLocal = migrationHost is "localhost" or "." or "(local)" or "127.0.0.1" ||
            migrationHost.StartsWith("localhost\\", StringComparison.Ordinal) || migrationHost.StartsWith(".\\", StringComparison.Ordinal);
        if (!isLocal || string.IsNullOrWhiteSpace(expected) || !expected.StartsWith("OrqelithAuth", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(expected, db.Database.GetDbConnection().Database, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Confirme SQL local y una base OrqelithAuth en ORQ_MFA_MIGRATION_DATABASE.");
        var result = await scope.ServiceProvider.GetRequiredService<MfaSecretMigration>().RunAsync(apply);
        Console.WriteLine($"MFA: protegidos={result.Protected}; verificados={result.AlreadyProtected}; pendientes={result.Pending}");
        if (result.Pending != 0)
            Environment.ExitCode = 2;
        return;
    }

    private static async Task ConfirmEmailAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Comando solo permitido en Development.");
        var email = Environment.GetEnvironmentVariable("ORQ_DEV_CONFIRM_EMAIL")?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("Configure ORQ_DEV_CONFIRM_EMAIL.");
        await using var scope = app.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var user = await manager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException("Usuario no encontrado.");
        user.EmailConfirmed = true;
        var result = await manager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("No se pudo confirmar email.");
        db.EventosAuditoria.Add(new OrqelithAuth.Modules.Auditoria.Entities.AuditEvent
        {
            CreadaUtc = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow(),
            ActorId = user.Id,
            Accion = "VERIFICACION_MANUAL_DEV"
        });
        await db.SaveChangesAsync();
        Console.WriteLine("Confirmación local de desarrollo registrada.");
        return;
    }

    private static async Task BootstrapGlobalAsync(WebApplication app)
    {
        if (!Console.IsInputRedirected)
            throw new InvalidOperationException("Ejecute CREAR_ADMIN_GLOBAL_LOCAL.ps1 para proporcionar la entrada privada.");
        var credentials = BootstrapCredentials.Read(Console.In);
        var email = credentials.Email;
        var password = credentials.Password;
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var role = await db.Roles.SingleOrDefaultAsync(r => r.NormalizedName == "ADMINISTRADORGLOBAL")
            ?? throw new InvalidOperationException("Aplique antes la migración de Auth.");
        if (await db.UserRoles.AnyAsync(u => u.RoleId == role.Id))
            throw new InvalidOperationException("Ya existe un administrador global. Bootstrap cancelado.");
        if (await um.FindByEmailAsync(email) is not null)
            throw new InvalidOperationException("Bootstrap exige un correo todavía no registrado.");
        var admin = new Usuario
        {
            FechaCreacionUtc = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow(),
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NombreCompleto = "Administrador Global",
            Activo = true,
            LockoutEnabled = true
        };
        var created = await um.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            var passwordErrors = created.Errors.Select(e => e.Code switch
            {
                "PasswordTooShort" => "Debe tener al menos 12 caracteres.",
                "PasswordRequiresDigit" => "Debe incluir al menos un numero.",
                "PasswordRequiresLower" => "Debe incluir al menos una minuscula.",
                "PasswordRequiresUpper" => "Debe incluir al menos una mayuscula.",
                "PasswordRequiresNonAlphanumeric" => "Debe incluir un caracter no alfanumerico.",
                "PasswordRequiresUniqueChars" => "Debe incluir al menos cuatro caracteres diferentes.",
                _ => null
            }).ToArray();
            if (passwordErrors.Length > 0 && passwordErrors.All(message => message is not null))
            {
                Console.WriteLine("No se pudo crear el Administrador Global: la contrasena no cumple la politica de seguridad.");
                foreach (var message in passwordErrors)
                    Console.WriteLine($" - {message}");
                Environment.ExitCode = 2;
                return;
            }

            throw new InvalidOperationException("No se pudo crear el administrador global. Identity: " +
                string.Join(" | ", created.Errors.Select(e => $"{e.Code}: {e.Description}")));
        }
        var assigned = await um.AddToRoleAsync(admin, OrqelithCommon.Constants.Roles.AdministradorGlobal);
        if (!assigned.Succeeded)
            throw new InvalidOperationException("No se pudo asignar el rol global. Identity: " +
                string.Join(" | ", assigned.Errors.Select(e => $"{e.Code}: {e.Description}")));
        db.EventosAuditoria.Add(new OrqelithAuth.Modules.Auditoria.Entities.AuditEvent
        {
            CreadaUtc = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow(),
            ActorId = admin.Id,
            Accion = "BOOTSTRAP_GLOBAL"
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Console.WriteLine("Administrador Global creado. Active MFA antes de administrar organizaciones.");
        return;
    }
}
