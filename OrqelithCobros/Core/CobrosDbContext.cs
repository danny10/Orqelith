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
using OrqelithCobros.Modules.Eventos.Entities;


namespace OrqelithCobros.Core;

public sealed class CobrosDbContext : DbContext
{
    private readonly ITenantScope _tenant;
    private readonly TimeProvider _clock;
    public CobrosDbContext(DbContextOptions<CobrosDbContext> options, ITenantScope? tenant = null, TimeProvider? clock = null) : base(options)
    {
        _tenant = tenant ?? new DenyTenantScope();
        _clock = clock ?? TimeProvider.System;
    }
    public Guid? TenantId => _tenant.OrganizationId;
    public Guid? ActorId => _tenant.ActorId;

    public DbSet<Cobro> Cobros => Set<Cobro>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();

    public DbSet<AuditRecord> AuditoriaOperaciones => Set<AuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AuditRecord>()
            .HasIndex(x => new { x.OrganizacionId, x.FechaUtc, x.Id })
            .HasDatabaseName("IX_AuditoriaOperaciones_ORG_FECHA_ID");
        // Conservar las conversiones explícitas de la migración inicial.
        modelBuilder.Entity<Cobro>().Property(x => x.TipoCobro).HasConversion<int>();
        modelBuilder.Entity<Cobro>().Property(x => x.Estado).HasConversion<int>();
        modelBuilder.Entity<Cobro>().HasQueryFilter(x => TenantId != null && x.OrganizacionId == TenantId);
        modelBuilder.Entity<Pago>().HasQueryFilter(x => TenantId != null && x.OrganizacionId == TenantId);
        modelBuilder.Entity<IdempotencyRecord>().HasQueryFilter(x => TenantId != null && x.OrganizacionId == TenantId);
        modelBuilder.Entity<OutboxEvent>().HasQueryFilter(x => TenantId != null && x.OrganizacionId == TenantId);
        modelBuilder.Entity<Cobro>().ToTable("Cobro", t =>
        {
            t.HasCheckConstraint("CK_Cobro_IMPORTES", "[VALOR_TOTAL] > 0 AND [SALDO_PENDIENTE] >= 0 AND [SALDO_PENDIENTE] <= [VALOR_TOTAL]");
            t.HasCheckConstraint("CK_Cobro_MONEDA", "LEN([MONEDA]) = 3");
        });
        modelBuilder.Entity<Pago>().ToTable("Pago", t =>
        {
            t.HasCheckConstraint("CK_Pago_IMPORTES", "[MONTO] > 0 AND [SALDO_ANTERIOR] > 0 AND [SALDO_POSTERIOR] >= 0 AND [SALDO_POSTERIOR] = [SALDO_ANTERIOR] - [MONTO]");
            t.HasCheckConstraint("CK_Pago_TIPO_MOVIMIENTO", "([TIPO_MOVIMIENTO] = 1 AND [SALDO_POSTERIOR] > 0) OR ([TIPO_MOVIMIENTO] = 2 AND [SALDO_POSTERIOR] = 0)");
        });
        // Restrict evita borrar registros de idempotencia en cascada.
        modelBuilder.Entity<IdempotencyRecord>().HasOne(x => x.Cobro).WithMany()
            .HasForeignKey(x => x.CobroId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Pago>().HasOne(x => x.Cobro).WithMany()
            .HasForeignKey(x => x.CobroId)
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
        foreach (var entry in ChangeTracker.Entries<Pago>())
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Los movimientos de pago confirmados no se pueden modificar ni eliminar.");

        var org = _tenant.OrganizationId;
        foreach (var entry in ChangeTracker.Entries<OutboxEvent>())
        {
            if (entry.State == EntityState.Added && (org is null || org == Guid.Empty || entry.Entity.OrganizacionId != org))
                throw new UnauthorizedAppException("Evento fuera de la organización seleccionada.");
            if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
                throw new InvalidOperationException("El Outbox todavía no admite modificaciones ni eliminaciones.");
        }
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
            if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
                continue;
            string? tipo = entry.Entity is Cobro ? "COBRO" : entry.Entity is Pago ? "PAGO" : null;
            Guid id = entry.Entity is Cobro c ? c.Id : entry.Entity is Pago p ? p.Id : Guid.Empty;
            if (tipo is not null)
                AuditoriaOperaciones.Add(AuditRecord.Create(_tenant.RequireOrganization(), _tenant.ActorId,
                    tipo, id, entry.State == EntityState.Added ? "CREAR" : "ACTUALIZAR", _clock));
        }
    }
}
