using System;
using System.Linq;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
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
builder.Host.UseSerilog((context, configuration) =>
{
    configuration.ReadFrom.Configuration(context.Configuration)
        .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", Serilog.Events.LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.AspNetCore.HttpLogging", Serilog.Events.LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", Serilog.Events.LogEventLevel.Warning)
        .Filter.ByExcluding(entry =>
        OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(entry.RenderMessage()) ||
        OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(entry.Exception?.ToString()) ||
        entry.Properties.Any(property => OrqelithCommon.Realtime.RealtimeLogSafety.IsCredentialProperty(property.Key) ||
            OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(property.Value.ToString())))
    .WriteTo.Console();
});

var connection = Environment.GetEnvironmentVariable("TRAMAVIREL_AUTH_DB_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure TRAMAVIREL_AUTH_DB_CONNECTION_STRING o ConnectionStrings:DefaultConnection.");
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
    options.Tokens.PasswordResetTokenProvider = RecoveryTokenProvider.ProviderName;
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AuthDbContext>().AddDefaultTokenProviders()
    .AddTokenProvider<RecoveryTokenProvider>(RecoveryTokenProvider.ProviderName);
// Preserve the existing Identity provider, default directory and application discriminator.
// Explicit certificate configuration encrypts newly generated keys for both Auth rings.
if (!string.IsNullOrWhiteSpace(builder.Configuration["Security:DataProtectionCertificatePath"]) ||
    (!OperatingSystem.IsWindows() && !builder.Environment.IsDevelopment()))
    MfaSecretProtector.ApplyKeyProtection(builder.Services.AddDataProtection(), builder.Configuration, builder.Environment);
// Preserve the existing confirmation provider and its keys; explicitly set 24 hours.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));
builder.Services.AddSingleton(_ => new AuthSecretKeyRing(MfaSecretProtector.CreateKeyRing(builder.Configuration, builder.Environment)));
builder.Services.AddSingleton(sp => new MfaSecretProtector(sp.GetRequiredService<AuthSecretKeyRing>().Provider));
builder.Services.AddScoped<IUserStore<Usuario>, ProtectedIdentityUserStore>();
builder.Services.AddScoped<MfaSecretMigration>();
builder.Services.AddOrqelithJwt(builder.Configuration, isIssuer: true);
builder.Services.AddHealthChecks().AddOrqelithSqlReadiness((services, ct) =>
    services.GetRequiredService<AuthDbContext>().Database.CanConnectAsync(ct));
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
                principal.FindAll(Permissions.ClaimType).Select(x => x.Value), mfa, mfaTs,
                Guid.TryParse(principal.FindFirst("ctx")?.Value, out var contextId) ? contextId : null, context.HttpContext.RequestAborted))
                context.Fail("Sesión revocada o permisos desactualizados.");
        }
    };
});
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<BrowserSessionTransport>();
builder.Services.AddScoped<OrqelithAuth.Modules.Modulos.Services.IModuleConfiguration, OrqelithAuth.Modules.Modulos.Services.ModuleConfiguration>();
builder.Services.AddScoped<OrqelithAuth.Modules.Organizaciones.Services.OrganizacionesService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Organizaciones.Services.IOrganizacionesService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Organizaciones.Services.OrganizacionesService>());
builder.Services.AddScoped<OrqelithAuth.Modules.MFA.Repository.MfaRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.MFA.Services.MfaService>();
builder.Services.AddScoped<OrqelithAuth.Modules.MFA.Services.IMfaService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.MFA.Services.MfaService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Password.Repository.PasswordRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Password.Services.PasswordService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Password.Services.IPasswordService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Password.Services.PasswordService>());
builder.Services.AddScoped<OrqelithAuth.Modules.EmailSecurity.Services.IPasswordRecoveryQueue>(sp =>
    new OrqelithAuth.Modules.EmailSecurity.Services.PasswordRecoveryQueue(
        sp.GetRequiredService<AuthDbContext>(),
        sp.GetRequiredService<AuthSecretKeyRing>().Provider,
        sp.GetRequiredService<TimeProvider>()));
builder.Services.AddHostedService<OrqelithAuth.Modules.EmailSecurity.Services.PasswordRecoveryWorker>();
builder.Services.AddScoped<OrqelithAuth.Modules.EmailSecurity.Repository.EmailSecurityRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.EmailSecurity.Services.EmailSecurityService>();
builder.Services.AddScoped<OrqelithAuth.Modules.EmailSecurity.Services.IEmailSecurityService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.EmailSecurity.Services.EmailSecurityService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Organizaciones.Repository.OrganizacionesRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Membresias.Repository.MembresiasRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Membresias.Services.MembresiasService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Membresias.Services.IMembresiasService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Membresias.Services.MembresiasService>());
builder.Services.AddScoped<OrqelithAuth.Modules.GestionUsuarios.Repository.GestionUsuariosRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.GestionUsuarios.Services.GestionUsuariosService>();
builder.Services.AddScoped<OrqelithAuth.Modules.GestionUsuarios.Services.IGestionUsuariosService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.GestionUsuarios.Services.GestionUsuariosService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Personal.Repository.CuentasPersonalesRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Personal.Services.CuentasPersonalesService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Personal.Services.ICuentasPersonalesService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Personal.Services.CuentasPersonalesService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Users.Repository.AccountProvisioningRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Users.Services.AccountProvisioningService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Auditoria.Repository.AuditoriaRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Auditoria.Services.AuditoriaService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Auditoria.Services.IAuditoriaService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Auditoria.Services.AuditoriaService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Estructura.Services.EstructuraService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Estructura.Services.IEstructuraService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Estructura.Services.EstructuraService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Estructura.Services.AsignacionSucursalService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Estructura.Services.IAsignacionSucursalService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Estructura.Services.AsignacionSucursalService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Personal.Services.EspacioPersonalService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Personal.Services.IEspacioPersonalService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Personal.Services.EspacioPersonalService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Flujos.Repository.FlujosRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Flujos.Services.FlujosService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Flujos.Services.IFlujosService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Flujos.Services.FlujosService>());
builder.Services.AddOptions<SecurityMailOptions>().Bind(builder.Configuration.GetSection("Mail"));
builder.Services.AddScoped<ISecurityEmailDelivery, SmtpEmailDelivery>();
builder.Services.AddScoped<OrqelithAuth.Modules.EspacioPersonal.Repository.EspacioPersonalRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Estructura.Repository.EstructuraRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Asignaciones.Repository.AsignacionSucursalRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Modulos.Repository.ModuleConfigurationRepository>();
builder.Services.AddScoped<OrqelithAuth.Modules.Modulos.Services.ModuleCatalogService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Modulos.Services.IModuleCatalogService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Modulos.Services.ModuleCatalogService>());
builder.Services.AddScoped<OrqelithAuth.Modules.Roles.Repository.RolRepository>();
builder.Services.AddScoped<IRolService, RolService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Geography.Services.GeographyService>();
builder.Services.AddScoped<OrqelithAuth.Modules.Geography.Services.IGeographyService>(sp => sp.GetRequiredService<OrqelithAuth.Modules.Geography.Services.GeographyService>());
builder.Services.AddScoped<JwtFunctions>();
// Limita los intentos en endpoints públicos de autenticación por dirección IP.
// Si se usa un proxy inverso, configurar primero el tratamiento de IPs confiables.
var authPermitLimit = builder.Configuration.GetValue("RateLimit:AuthPermitLimit", 10);
var authWindowSeconds = builder.Configuration.GetValue("RateLimit:AuthWindowSeconds", 60);
var refreshPermitLimit = builder.Configuration.GetValue("RateLimit:RefreshPermitLimit", 60);
var contextPermitLimit = builder.Configuration.GetValue("RateLimit:ContextPermitLimit", 30);
if (authPermitLimit < 5 || authPermitLimit > 1000 || authWindowSeconds < 1 || authWindowSeconds > 3600 || refreshPermitLimit < 5 || refreshPermitLimit > 10000 || contextPermitLimit < 5 || contextPermitLimit > 10000)
    throw new InvalidOperationException("RateLimit: parámetros fuera del rango permitido.");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    void AddLimit(string name, int limit)
    {
        options.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ApiRateLimitExtensions.ClientPartitionKey(context),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromSeconds(authWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    }
    AddLimit("auth-public", authPermitLimit);
    AddLimit("auth-refresh", refreshPermitLimit);
    AddLimit("auth-context", contextPermitLimit);
});
builder.Services.AddOrqelithApiRateLimit(builder.Configuration, 600);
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
app.UseOrqelithProtectedApi(useAngularCors: false, afterAuthentication: pipeline => pipeline.Use(async (context, next) =>
{
    if (PasswordChangeRestriction.IsRequired(context.User) &&
        !PasswordChangeRestriction.AllowsAuthRequest(context.Request.Method, context.Request.Path.Value))
    {
        await Results.Problem(statusCode: 403, title: "Debes cambiar tu contraseña inicial.").ExecuteAsync(context);
        return;
    }
    await next(context);
}));
app.MapControllers();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "OrqelithAuth"
})).AllowAnonymous();

if (await AuthOfflineCommands.RunIfRequestedAsync(app, args, connection))
    return;

app.Run();
