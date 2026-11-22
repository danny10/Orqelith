using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithCommon.Auditing;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Entities;


namespace OrqelithCobros.Core;

public sealed class CobrosDbContext : DbContext
{
    private readonly ITenantScope _tenant;
    public CobrosDbContext(DbContextOptions<CobrosDbContext> options, ITenantScope? tenant = null) : base(options)
        => _tenant = tenant ?? new DenyTenantScope();
    public Guid? TenantId => _tenant.OrganizationId;
    public Guid? ActorId => _tenant.ActorId;
    public bool GlobalUnscoped => _tenant.IsGlobal && _tenant.OrganizationId is null;

    public DbSet<Cobro> Cobros => Set<Cobro>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<Pago> Pagos => Set<Pago>();

    public DbSet<AuditRecord> AuditoriaOperaciones => Set<AuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Conservar las conversiones explícitas de la migración inicial.
        modelBuilder.Entity<Cobro>().Property(x => x.TipoCobro).HasConversion<int>();
        modelBuilder.Entity<Cobro>().Property(x => x.Estado).HasConversion<int>();
        modelBuilder.Entity<Cobro>().HasQueryFilter(x => x.OrganizacionId != null && (GlobalUnscoped ||
            (TenantId != null && x.OrganizacionId == TenantId)));
        modelBuilder.Entity<Pago>().HasQueryFilter(x => x.OrganizacionId != null && (GlobalUnscoped ||
            (TenantId != null && x.OrganizacionId == TenantId)));
        modelBuilder.Entity<IdempotencyRecord>().HasQueryFilter(x => x.OrganizacionId != null && (GlobalUnscoped ||
            (TenantId != null && x.OrganizacionId == TenantId)));
        // Restrict evita borrar registros de idempotencia en cascada.
        modelBuilder.Entity<IdempotencyRecord>().HasOne(x => x.Cobro).WithMany()
            .HasForeignKey(x => x.CobroId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Pago>().HasOne(x => x.Cobro).WithMany()
            .HasForeignKey(x => x.CobroId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var org = _tenant.OrganizationId;
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is Cobro || entry.Entity is Pago || entry.Entity is IdempotencyRecord)
            {
                if (entry.State == EntityState.Added)
                {
                    var targetOrg = _tenant.RequireOrganization();
                    entry.Property("OrganizacionId").CurrentValue = targetOrg;
                }
                if (entry.State == EntityState.Modified)
                {
                    if (org is null || !Equals(entry.Property("OrganizacionId").CurrentValue, org))
                        throw new UnauthorizedAppException("Registro fuera de la organización seleccionada.");
                    entry.Property("OrganizacionId").IsModified = false;
                }
            }
        }
        foreach (var entry in ChangeTracker.Entries().ToArray())
        {
            if (entry.State != EntityState.Added && entry.State != EntityState.Modified) continue;
            string? tipo = entry.Entity is Cobro ? "COBRO" : entry.Entity is Pago ? "PAGO" : null;
            Guid id = entry.Entity is Cobro c ? c.Id : entry.Entity is Pago p ? p.Id : Guid.Empty;
            if (tipo is not null)
                AuditoriaOperaciones.Add(new AuditRecord {
                    OrganizacionId = _tenant.RequireOrganization(), ActorId = _tenant.ActorId,
                    TipoRegistro = tipo, RegistroId = id,
                    Operacion = entry.State == EntityState.Added ? "CREAR" : "ACTUALIZAR" });
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
