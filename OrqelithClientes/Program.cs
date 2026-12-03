using System.Linq;
using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Extensions;
using OrqelithCommon.Security;
using OrqelithCommon.Realtime;
using OrqelithCommon.Operations;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration)
    // Do not record routine hosting diagnostics containing the full request query string.
    .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore.HttpLogging", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
    .Filter.ByExcluding(entry =>
        OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(entry.RenderMessage()) ||
        OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(entry.Exception?.ToString()) ||
        entry.Properties.Any(property => OrqelithCommon.Realtime.RealtimeLogSafety.IsCredentialProperty(property.Key) ||
            OrqelithCommon.Realtime.RealtimeLogSafety.ContainsCredentialMarker(property.Value.ToString())))
    .WriteTo.Console());

var connection = Environment.GetEnvironmentVariable("TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING o ConnectionStrings:DefaultConnection.");
builder.Services.AddDbContext<ClientesDbContext>(options => options.UseSqlServer(connection, sql => sql.CommandTimeout(60)));
builder.Services.AddOrqelithJwt(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantScope, HttpTenantScope>();
builder.Services.AddOrqelithRemoteSessionValidation(builder.Configuration, builder.Environment, BusinessModules.Clientes);
builder.Services.AddOrqelithTenantRealtime("Clientes");
builder.Services.AddHealthChecks().AddOrqelithSqlReadiness((services, ct) =>
    services.GetRequiredService<ClientesDbContext>().Database.CanConnectAsync(ct))
    .AddCheck<RemoteAuthReadinessCheck>("auth_dependency");
builder.Services.AddScoped<IPersonaRepository, PersonaRepository>();
builder.Services.AddScoped<IPersonaService, PersonaService>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IEmpresaService, EmpresaService>();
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
    service = "OrqelithClientes"
})).AllowAnonymous();
app.Run();
