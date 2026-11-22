using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithCommon.Auditing;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Personas.Entities;

namespace OrqelithClientes.Core;

public sealed class ClientesDbContext : DbContext
{
    private readonly ITenantScope _tenant;
    public ClientesDbContext(DbContextOptions<ClientesDbContext> options, ITenantScope? tenant = null) : base(options)
        => _tenant = tenant ?? new DenyTenantScope();
    public Guid? TenantId => _tenant.OrganizationId;
    public bool GlobalUnscoped => _tenant.IsGlobal && _tenant.OrganizationId is null;

    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<Empresa> Empresas => Set<Empresa>();

    public DbSet<AuditRecord> AuditoriaOperaciones => Set<AuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Mantener la conversión explícita de la migración inicial.
        modelBuilder.Entity<Persona>().Property(x => x.TipoPersona).HasConversion<int>();
        modelBuilder.Entity<Persona>().HasQueryFilter(x =>
            x.OrganizacionId != null && (GlobalUnscoped || (TenantId != null && x.OrganizacionId == TenantId)));
        modelBuilder.Entity<Empresa>().HasQueryFilter(x =>
            x.Persona.OrganizacionId != null && (GlobalUnscoped || (TenantId != null && x.Persona.OrganizacionId == TenantId)));
        // Relación 1:1 con PK compartida; no se expresa inequívocamente solo con atributos.
        modelBuilder.Entity<Empresa>().HasOne(x => x.Persona).WithOne()
            .HasForeignKey<Empresa>(x => x.PersonaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Persona>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.OrganizacionId = _tenant.RequireOrganization();
            if (entry.State == EntityState.Modified)
            {
                if (entry.Entity.OrganizacionId != _tenant.RequireOrganization())
                    throw new UnauthorizedAppException("Registro fuera de la organización seleccionada.");
                entry.Property(x => x.OrganizacionId).IsModified = false;
            }
        }
        foreach (var entry in ChangeTracker.Entries().ToArray())
        {
            if (entry.Entity is Persona persona && (entry.State == EntityState.Added || entry.State == EntityState.Modified))
                AuditoriaOperaciones.Add(new AuditRecord {
                    OrganizacionId = _tenant.RequireOrganization(), ActorId = _tenant.ActorId,
                    TipoRegistro = "PERSONA", RegistroId = persona.Id,
                    Operacion = entry.State == EntityState.Added ? "CREAR" : "ACTUALIZAR" });
            if (entry.Entity is Empresa empresa && (entry.State == EntityState.Added || entry.State == EntityState.Modified))
                AuditoriaOperaciones.Add(new AuditRecord {
                    OrganizacionId = _tenant.RequireOrganization(), ActorId = _tenant.ActorId,
                    TipoRegistro = "EMPRESA_CLIENTE", RegistroId = empresa.PersonaId,
                    Operacion = entry.State == EntityState.Added ? "CREAR" : "ACTUALIZAR" });
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
