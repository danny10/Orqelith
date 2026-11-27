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

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

var connection = Environment.GetEnvironmentVariable("CLIENTES_DB_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Configure CLIENTES_DB_CONNECTION_STRING o ConnectionStrings:DefaultConnection.");
builder.Services.AddDbContext<ClientesDbContext>(options => options.UseSqlServer(connection, sql => sql.CommandTimeout(60)));
builder.Services.AddOrqelithJwt(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantScope, HttpTenantScope>();
builder.Services.AddOrqelithRemoteSessionValidation(builder.Configuration, builder.Environment);
builder.Services.AddOrqelithTenantRealtime("Clientes");
builder.Services.AddHealthChecks().AddCheck<SqlReadinessCheck<ClientesDbContext>>("sql_server")
    .AddCheck<RemoteAuthReadinessCheck>("auth_dependency");
builder.Services.AddScoped<IPersonaRepository, PersonaRepository>();
builder.Services.AddScoped<IPersonaService, PersonaService>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IEmpresaService, EmpresaService>();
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
    service = "OrqelithClientes"
})).AllowAnonymous();
app.Run();
