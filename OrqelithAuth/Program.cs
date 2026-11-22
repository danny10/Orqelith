using System;
using System.Linq;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Roles.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Extensions;
using OrqelithCommon.Security;
using OrqelithCommon.Operations;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

var connection = Environment.GetEnvironmentVariable("AUTH_DB_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure AUTH_DB_CONNECTION_STRING o ConnectionStrings:DefaultConnection.");
builder.Services.AddDbContext<AuthDbContext>(options => options.UseSqlServer(connection, sql => sql.CommandTimeout(60)));
builder.Services.AddIdentityCore<Usuario>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequiredUniqueChars = 4;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AuthDbContext>().AddDefaultTokenProviders();
builder.Services.AddOrqelithJwt(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<SqlReadinessCheck<AuthDbContext>>("sql_server");
// Auth también valida en SQL la sesión y los permisos de CADA JWT.
// Sin esto, un JWT revocado podría crear una sesión nueva en /contexto.
builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;
            if (!Guid.TryParse(principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) ||
                !Guid.TryParse(principal?.FindFirst("sid")?.Value, out var sid))
            {
                context.Fail("Sesión inválida.");
                return;
            }
            Guid? org = Guid.TryParse(principal.FindFirst("org_id")?.Value, out var orgId) ? orgId : null;
            bool mfa = principal.HasClaim("amr", "mfa");
            DateTimeOffset? mfaTs = long.TryParse(principal.FindFirst("mfa_ts")?.Value, out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
            var auth = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
            if (!await auth.ValidateClaimsAsync(userId, sid, org,
                principal.FindAll(ClaimTypes.Role).Select(x => x.Value),
                principal.FindAll(Permissions.ClaimType).Select(x => x.Value), mfa, mfaTs))
                context.Fail("Sesión revocada o permisos desactualizados.");
        }
    };
});
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISecurityEmailDelivery, SmtpEmailDelivery>();
builder.Services.AddScoped<IRolService, RolService>();
builder.Services.AddScoped<JwtFunctions>();
// Limita los intentos en endpoints públicos de autenticación por dirección IP.
// Si se usa un proxy inverso, configurar primero el tratamiento de IPs confiables.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-public", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseOrqelithHttpsBoundary(app.Configuration);
app.UseOrqelithTrace();
app.UseSerilogRequestLogging(options =>
    options.EnrichDiagnosticContext = (diagnostic, http) =>
        diagnostic.Set("TraceId", http.TraceIdentifier));
app.UseOrqelithErrors();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "OrqelithAuth" })).AllowAnonymous();

// Solo consola local y ambiente Development: verificación manual tras comprobar titularidad
// fuera de banda. NO hay endpoint HTTP ni esta opción en Production.
if (args.Contains("--dev-confirm-email", StringComparer.OrdinalIgnoreCase))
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
    if (!result.Succeeded) throw new InvalidOperationException("No se pudo confirmar email.");
    db.EventosAuditoria.Add(new OrqelithAuth.Modules.Auditoria.Entities.AuditEvent
    { ActorId = user.Id, Accion = "VERIFICACION_MANUAL_DEV" });
    await db.SaveChangesAsync();
    Console.WriteLine("Confirmación local de desarrollo registrada.");
    return;
}
if (args.Contains("--bootstrap-global", StringComparer.OrdinalIgnoreCase))
{
    var email = Environment.GetEnvironmentVariable("ORQ_BOOTSTRAP_EMAIL")?.Trim();
    var password = Environment.GetEnvironmentVariable("ORQ_BOOTSTRAP_PASSWORD");
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        throw new InvalidOperationException("Bootstrap requiere ORQ_BOOTSTRAP_EMAIL y ORQ_BOOTSTRAP_PASSWORD.");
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
    var admin = new Usuario { Id = Guid.NewGuid(), UserName = email, Email = email,
        EmailConfirmed = true, NombreCompleto = "Administrador Global", Activo = true, LockoutEnabled = true };
    var created = await um.CreateAsync(admin, password);
    if (!created.Succeeded)
        throw new InvalidOperationException("No se pudo crear el administrador global. Identity: " +
            string.Join(" | ", created.Errors.Select(e => $"{e.Code}: {e.Description}")));
    var assigned = await um.AddToRoleAsync(admin, OrqelithCommon.Constants.Roles.AdministradorGlobal);
    if (!assigned.Succeeded)
        throw new InvalidOperationException("No se pudo asignar el rol global. Identity: " +
            string.Join(" | ", assigned.Errors.Select(e => $"{e.Code}: {e.Description}")));
    db.EventosAuditoria.Add(new OrqelithAuth.Modules.Auditoria.Entities.AuditEvent
    { ActorId = admin.Id, Accion = "BOOTSTRAP_GLOBAL" });
    await db.SaveChangesAsync();
    await tx.CommitAsync();
    Environment.SetEnvironmentVariable("ORQ_BOOTSTRAP_PASSWORD", null);
    Console.WriteLine("Administrador Global creado. Active MFA antes de administrar organizaciones.");
    return;
}

app.Run();
