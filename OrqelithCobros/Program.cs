using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Net.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrqelithCobros.Core;
using OrqelithCobros.Operations;
using OrqelithCobros.Integrations;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Cobros.Services;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCobros.Modules.Pagos.Services;
using OrqelithCobros.Modules.Conciliacion.Services;
using OrqelithCommon.Extensions;
using OrqelithCommon.Security;
using OrqelithCommon.Realtime;
using OrqelithCommon.Operations;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration).WriteTo.Console());
// Cada microservicio obtiene su conexión desde su configuración local o variable de entorno.
// El appsettings.Development.json permite usar F5 sin configurar variables del sistema.
var connection = Environment.GetEnvironmentVariable("COBROS_DB_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure COBROS_DB_CONNECTION_STRING o ConnectionStrings:DefaultConnection.");
var clientesBaseUrl = builder.Configuration["Services:ClientesBaseUrl"];
if (!Uri.TryCreate(clientesBaseUrl, UriKind.Absolute, out var clientesUri))
    throw new InvalidOperationException("Services:ClientesBaseUrl no es una URL absoluta válida.");
// Nunca permitir HTTP remoto por accidente al reenviar JWT.
// La excepción Docker requiere un opt-in explícito, el nombre de servicio interno exacto
// y Development. La red Docker de desarrollo no sustituye TLS en producción.
var allowDockerHttp = builder.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("Services:AllowDockerHttpInDevelopment")
    && clientesUri.Scheme == Uri.UriSchemeHttp
    && string.Equals(clientesUri.Host, "clientes", StringComparison.OrdinalIgnoreCase)
    && clientesUri.Port == 8080;
var allowLocalHttp = builder.Environment.IsDevelopment()
    && clientesUri.IsLoopback
    && clientesUri.Scheme == Uri.UriSchemeHttp;
if (clientesUri.Scheme != Uri.UriSchemeHttps && !allowLocalHttp && !allowDockerHttp)
    throw new InvalidOperationException("Services:ClientesBaseUrl requiere HTTPS (HTTP local de Development o Docker opt-in únicamente).");
builder.Services.AddDbContext<CobrosDbContext>(options => options.UseSqlServer(connection, sql => sql.CommandTimeout(60)));
builder.Services.AddOrqelithJwt(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantScope, HttpTenantScope>();
builder.Services.AddOrqelithRemoteSessionValidation(builder.Configuration, builder.Environment);
builder.Services.AddOrqelithTenantRealtime("Cobros");
builder.Services.AddHealthChecks().AddCheck<SqlReadinessCheck<CobrosDbContext>>("sql_server")
    .AddCheck<RemoteAuthReadinessCheck>("auth_dependency")
    .AddCheck<RemoteClientesReadinessCheck>("clientes_dependency");
builder.Services.AddHttpClient("orqelith-clientes-readiness", client =>
{
    client.BaseAddress = clientesUri;
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient<IClientesApiClient, ClientesApiClient>(client =>
{
    client.BaseAddress = clientesUri;
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<ICobroRepository, CobroRepository>();
builder.Services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();
builder.Services.AddScoped<ICobroService, CobroService>();
builder.Services.AddScoped<IPagoRepository, PagoRepository>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<ConciliacionService>();
builder.Services.AddCors(options => options.AddPolicy("orqelith-angular", policy =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? (builder.Environment.IsDevelopment()
            ? new[] { "http://localhost:4200" } : Array.Empty<string>());
    if (origins.Length > 0)
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
}));
builder.Services.AddOrqelithApiRateLimit(builder.Configuration, 300);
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
app.UseCors("orqelith-angular");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<TenantChangesHub>("/hubs/tenant", options => options.CloseOnAuthenticationExpiration = true);
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "OrqelithCobros"
})).AllowAnonymous();
app.Run();
