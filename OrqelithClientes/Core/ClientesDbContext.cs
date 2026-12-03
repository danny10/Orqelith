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
using OrqelithClientes.Modules.Personas.Mapper;

namespace OrqelithClientes.Core;

public sealed class ClientesDbContext : DbContext
{
    private readonly ITenantScope _tenant;
    private readonly TimeProvider _clock;
    public ClientesDbContext(DbContextOptions<ClientesDbContext> options, ITenantScope? tenant = null, TimeProvider? clock = null) : base(options)
    {
        _tenant = tenant ?? new DenyTenantScope();
        _clock = clock ?? TimeProvider.System;
    }
    public Guid? TenantId => _tenant.OrganizationId;

    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<Empresa> Empresas => Set<Empresa>();

    public DbSet<AuditRecord> AuditoriaOperaciones => Set<AuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AuditRecord>()
            .HasIndex(x => new { x.OrganizacionId, x.FechaUtc, x.Id })
            .HasDatabaseName("IX_AuditoriaOperaciones_ORG_FECHA_ID");
        // Mantener la conversión explícita de la migración inicial.
        modelBuilder.Entity<Persona>().Property(x => x.TipoPersona).HasConversion<int>();
        var document = modelBuilder.Entity<Persona>();
        document.Property<string>(DocumentIdentity.KeyProperty)
            .HasMaxLength(30).HasColumnType("nvarchar(30)").HasColumnName(DocumentIdentity.KeyColumn)
            .HasComputedColumnSql(DocumentIdentity.ComputedSql, stored: true);
        document.HasIndex(nameof(Persona.OrganizacionId), nameof(Persona.TipoDocumento), DocumentIdentity.KeyProperty)
            .IsUnique().HasDatabaseName(DocumentIdentity.KeyIndex).HasFilter("[ORGANIZACION_ID] IS NOT NULL");
        document.ToTable("Persona", t => t.HasCheckConstraint(DocumentIdentity.KeyConstraint, DocumentIdentity.ValidKeySql));
        modelBuilder.Entity<Persona>().HasQueryFilter(x =>
            TenantId != null && x.OrganizacionId == TenantId);
        modelBuilder.Entity<Empresa>().HasQueryFilter(x =>
            TenantId != null && x.Persona.OrganizacionId == TenantId);
        // Relación 1:1 con PK compartida; no se expresa inequívocamente solo con atributos.
        modelBuilder.Entity<Empresa>().HasOne(x => x.Persona).WithOne()
            .HasForeignKey<Empresa>(x => x.PersonaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepareChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void PrepareChanges()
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
                AuditoriaOperaciones.Add(AuditRecord.Create(_tenant.RequireOrganization(), _tenant.ActorId,
                    "PERSONA", persona.Id, entry.State == EntityState.Added ? "CREAR" : "ACTUALIZAR", _clock));
            if (entry.Entity is Empresa empresa && (entry.State == EntityState.Added || entry.State == EntityState.Modified))
                AuditoriaOperaciones.Add(AuditRecord.Create(_tenant.RequireOrganization(), _tenant.ActorId,
                    "EMPRESA_CLIENTE", empresa.PersonaId, entry.State == EntityState.Added ? "CREAR" : "ACTUALIZAR", _clock));
        }
    }
}
