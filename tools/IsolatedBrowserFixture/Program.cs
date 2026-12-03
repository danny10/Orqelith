using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using OrqelithAuth.Modules.Auth.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Orqelith.Tests.Shared;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Security;

// Test-only executable. No existing database name or connection string is accepted.
var root = new DirectoryInfo(Directory.GetCurrentDirectory());
if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("ORQELITH_E2E_ISOLATED") != "1" ||
    root.Name != "candidato" || root.Parent is null ||
    !root.Parent.Name.StartsWith("validacion_aislada_", StringComparison.Ordinal) ||
    !File.Exists(Path.Combine(root.FullName, "Orqelith.sln")) || args.Length != 0)
    throw new InvalidOperationException("Solo se admite la copia candidata del validador aislado.");
var password = Environment.GetEnvironmentVariable("ORQELITH_E2E_PASSWORD") ?? "";
if (password.Length < 24) throw new InvalidOperationException("Falta credencial sintética de prueba.");
const string master = "Server=localhost;Database=master;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;Pooling=false;";
var auth = SqlTestDatabase.Create(master, "OrqelithAuthTests_", SqlTestHost.LocalhostMaster);
var clientes = SqlTestDatabase.Create(master, "OrqelithClientesTests_", SqlTestHost.LocalhostMaster);
var cobros = SqlTestDatabase.Create(master, "OrqelithCobrosTests_", SqlTestHost.LocalhostMaster);
var databases = new[] { auth, clientes, cobros };
var manifestPath = Path.Combine(root.Parent.FullName, "real-e2e-fixture.json");
var allocated = new List<SqlConnectionStringBuilder>();
var orgA = new Organizacion { Nombre = "E2E Empresa A" };
var orgB = new Organizacion { Nombre = "E2E Empresa B" };
var orgC = new Organizacion { Nombre = "E2E Empresa sin acceso" };
var admin = NewUser("e2e-admin@example.test", password);
var oper = NewUser("e2e-operator@example.test", password);
var company = NewUser("e2e-company@example.test", password);
var global = NewUser("e2e-global@example.test", password);
var recovery = Environment.GetEnvironmentVariable("ORQELITH_E2E_RECOVERY") ?? "";
if (recovery.Length != 32 || !recovery.All(Uri.IsHexDigit))
    throw new InvalidOperationException("Falta código sintético de recuperación.");
global.TwoFactorEnabled = true;
global.MfaRecoveryHashes = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(recovery.ToUpperInvariant())));
var keyDirectory = Path.Combine(root.Parent.FullName, "real-e2e-private", "mfa");
Directory.CreateDirectory(keyDirectory);
var protection = DataProtectionProvider.Create(new DirectoryInfo(keyDirectory), builder =>
{
    builder.SetApplicationName("Orqelith.Auth.Mfa.v1");
    if (OperatingSystem.IsWindows()) builder.ProtectKeysWithDpapi();
});
var protector = new MfaSecretProtector(protection);
// A synthetic authenticator is also enrolled; use the one-time recovery factor in the browser test.
var base32 = string.Concat(RandomNumberGenerator.GetBytes(32).Select(b => "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"[b & 31]));
var personA = Guid.NewGuid(); var personB = Guid.NewGuid();
var chargeA = Guid.NewGuid(); var chargeB = Guid.NewGuid();
var created = new List<string>();
try
{
    // Create only new, random names. Record ownership only after CREATE succeeds.
    await using (var sql = new SqlConnection(master))
    {
        await sql.OpenAsync();
        foreach (var db in databases)
        {
            var name = db.InitialCatalog;
            if (!System.Text.RegularExpressions.Regex.IsMatch(name,
                    @"^Orqelith(?:Auth|Clientes|Cobros)Tests_[a-f0-9]{32}$"))
                throw new InvalidOperationException("Nombre de base de prueba inválido.");
            await using var exists = new SqlCommand("SELECT DB_ID(@name)", sql);
            exists.Parameters.AddWithValue("@name", name);
            var existing = await exists.ExecuteScalarAsync();
            if (existing is not null && existing is not DBNull)
                throw new InvalidOperationException("La base generada ya existe; se cancela sin modificarla.");
            // Identifier has a closed prefix and a generated hexadecimal suffix; never user input.
            await using var create = new SqlCommand($"CREATE DATABASE [{name}]", sql) { CommandTimeout = 120 };
            await create.ExecuteNonQueryAsync();
            allocated.Add(db); created.Add(name);
            Console.WriteLine($"Base sintética creada: {name}");
        }
    }
    var authOptions = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(auth.ConnectionString).Options;
    var clientesOptions = new DbContextOptionsBuilder<ClientesDbContext>().UseSqlServer(clientes.ConnectionString).Options;
    var cobrosOptions = new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(cobros.ConnectionString).Options;
    await using (var db = new AuthDbContext(authOptions))
    {
        await Migrate(db, 20);
        db.Organizaciones.AddRange(orgA, orgB, orgC);
        db.Users.AddRange(admin, oper, company, global);
        var globalRole = await db.Roles.SingleAsync(r => r.Name == Roles.AdministradorGlobal);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = global.Id, RoleId = globalRole.Id });
        db.UserTokens.Add(new IdentityUserToken<Guid> { UserId = global.Id,
            LoginProvider = MfaSecretProtector.LoginProvider, Name = MfaSecretProtector.Authenticator,
            Value = protector.Protect(global.Id, MfaSecretProtector.Authenticator, base32) });
        db.Membresias.AddRange(
            new Membresia { OrganizacionId = orgA.Id, UsuarioId = admin.Id, Rol = Roles.AdministradorEmpresa },
            new Membresia { OrganizacionId = orgB.Id, UsuarioId = admin.Id, Rol = Roles.AdministradorEmpresa },
            new Membresia { OrganizacionId = orgA.Id, UsuarioId = oper.Id, Rol = Roles.Operador, Permisos = Permissions.CobrosRead },
            new Membresia { OrganizacionId = orgA.Id, UsuarioId = company.Id, Rol = Roles.AdministradorEmpresa });
        await db.SaveChangesAsync();
    }
    await using (var db = new ClientesDbContext(clientesOptions)) await Migrate(db, 8);
    await using (var db = new CobrosDbContext(cobrosOptions)) await Migrate(db, 10);
    foreach (var item in new[] { (orgA.Id, personA, chargeA, "E2EA001"), (orgB.Id, personB, chargeB, "E2EB001") })
    {
        var tenant = new FixtureTenant(item.Item1, admin.Id);
        await using (var db = new ClientesDbContext(clientesOptions, tenant))
        {
            db.Personas.Add(new Persona { Id = item.Item2, PropietarioUsuarioId = admin.Id,
                TipoPersona = TipoPersona.Natural, TipoDocumento = "CC", NumeroDocumento = item.Item4,
                Nombres = "Sintetico", Apellidos = "E2E", Email = "customer@example.test", Pais = "Colombia" });
            await db.SaveChangesAsync();
        }
        await using (var db = new CobrosDbContext(cobrosOptions, tenant))
        {
            db.Cobros.Add(new Cobro { Id = item.Item3, PersonaId = item.Item2, UsuarioId = admin.Id,
                NombreCliente = "Cliente E2E", TipoCobro = TipoCobro.Individual, Descripcion = "Cobro sintético",
                ValorTotal = 100, SaldoPendiente = 100, FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)) });
            await db.SaveChangesAsync();
        }
    }
    // Only generated DB names, synthetic emails and synthetic identifiers; no secrets or tokens.
    var manifest = new { authDb = auth.InitialCatalog, clientesDb = clientes.InitialCatalog, cobrosDb = cobros.InitialCatalog,
        adminEmail = admin.Email, operatorEmail = oper.Email, companyEmail = company.Email, globalEmail = global.Email, orgA = orgA.Id, orgB = orgB.Id, orgC = orgC.Id,
        personA, personB, chargeA, chargeB, migrationCounts = new[] {20,8,10} };
    await using (var file = new FileStream(manifestPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        await JsonSerializer.SerializeAsync(file, manifest);
    Console.WriteLine("E2E_FIXTURE_READY");
    // Parent owns this process and closes stdin on success or failure, after stopping the hosts.
    _ = await Console.In.ReadLineAsync();
}
finally
{
    SqlConnection.ClearAllPools();
    var failures = new List<string>();
    foreach (var db in allocated.AsEnumerable().Reverse())
    {
        try
        {
            await using var sql = new SqlConnection(master);
            await sql.OpenAsync();
            // Only databases successfully created by this exact process are eligible for cleanup.
            await using var drop = new SqlCommand($"DROP DATABASE [{db.InitialCatalog}]", sql) { CommandTimeout = 120 };
            await drop.ExecuteNonQueryAsync();
            Console.WriteLine($"Base sintética retirada: {db.InitialCatalog}");
        }
        catch (Exception) { failures.Add(db.InitialCatalog); }
    }
    if (failures.Count > 0) throw new InvalidOperationException("Limpieza pendiente de bases sintéticas: " + string.Join(", ", failures));
    if (created.Count == 3) Console.WriteLine("E2E_FIXTURE_CLEANED");
}

static Usuario NewUser(string email, string password)
{
    var user = new Usuario { Id = Guid.NewGuid(), UserName = email, NormalizedUserName = email.ToUpperInvariant(),
        Email = email, NormalizedEmail = email.ToUpperInvariant(), NombreCompleto = "Cuenta sintética E2E",
        EmailConfirmed = true, Activo = true, LockoutEnabled = true,
        SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString() };
    user.PasswordHash = new PasswordHasher<Usuario>().HashPassword(user, password);
    return user;
}
static async Task Migrate(DbContext db, int expected)
{
    await db.Database.MigrateAsync();
    if ((await db.Database.GetAppliedMigrationsAsync()).Count() != expected ||
        (await db.Database.GetPendingMigrationsAsync()).Any())
        throw new InvalidOperationException("Inventario de migraciones E2E inesperado.");
}
sealed class FixtureTenant(Guid organization, Guid actor) : ITenantScope
{
    public Guid? OrganizationId => organization;
    public Guid? ActorId => actor;
    public bool IsGlobal => false;
    public Guid RequireOrganization() => organization;
}
