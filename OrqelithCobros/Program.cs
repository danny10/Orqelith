using System.Linq;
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
using OrqelithCobros.Modules.Conciliacion.Repository;
using OrqelithCommon.Extensions;
using OrqelithCommon.Security;
using OrqelithCommon.Realtime;
using OrqelithCommon.Operations;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration)
    .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore.HttpLogging", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", Serilog.Events.LogEventLevel.Warning)
    .Filter.ByExcluding(entry =>
        OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(entry.RenderMessage()) ||
        OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(entry.Exception?.ToString()) ||
        entry.Properties.Any(property => OrqelithCommon.Realtime.RealtimeLogSafety.IsCredentialProperty(property.Key) ||
            OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(property.Value.ToString())))
    .WriteTo.Console());
// Cada microservicio obtiene su conexión desde su configuración local o variable de entorno.
// El appsettings.Development.json permite usar F5 sin configurar variables del sistema.
var connection = Environment.GetEnvironmentVariable("TRAMAVIREL_COBROS_DB_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure TRAMAVIREL_COBROS_DB_CONNECTION_STRING o ConnectionStrings:DefaultConnection.");
var clientesUri = ServiceEndpoint.Validate(builder.Configuration["Services:ClientesBaseUrl"],
    builder.Environment.IsDevelopment(), builder.Configuration.GetValue<bool>("Services:AllowDockerHttpInDevelopment"),
    "clientes", "Services:ClientesBaseUrl");
builder.Services.AddDbContext<CobrosDbContext>(options => options.UseSqlServer(connection, sql => sql.CommandTimeout(60)));
builder.Services.AddOrqelithJwt(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantScope, HttpTenantScope>();
builder.Services.AddOrqelithRemoteSessionValidation(builder.Configuration, builder.Environment, BusinessModules.Cobros);
builder.Services.AddOrqelithTenantRealtime("Cobros");
builder.Services.AddHealthChecks().AddOrqelithSqlReadiness((services, ct) =>
    services.GetRequiredService<CobrosDbContext>().Database.CanConnectAsync(ct))
    .AddCheck<RemoteAuthReadinessCheck>("auth_dependency")
    .AddCheck<RemoteClientesReadinessCheck>("clientes_dependency");
builder.Services.AddHttpClient("orqelith-clientes-readiness", client =>
{
    client.BaseAddress = clientesUri;
    client.Timeout = TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<IClientesApiClient, ClientesApiClient>(client =>
{
    client.BaseAddress = clientesUri;
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<ICobroRepository, CobroRepository>();
builder.Services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();
builder.Services.AddScoped<ICobroService, CobroService>();
builder.Services.AddScoped<IRealtimeResourceOwner, CobroRealtimeResourceOwner>();
builder.Services.AddScoped<IPagoRepository, PagoRepository>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<ConciliacionRepository>();
builder.Services.AddScoped<ConciliacionService>();
builder.Services.AddOrqelithAngularCors(builder.Configuration, builder.Environment);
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
app.UseOrqelithProtectedApi(useAngularCors: true);
app.MapControllers();
app.MapHub<TenantChangesHub>("/hubs/tenant", options => options.CloseOnAuthenticationExpiration = true);
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "OrqelithCobros"
})).AllowAnonymous();
app.Run();
