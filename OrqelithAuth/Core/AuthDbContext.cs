using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Modulos.Entities;
using OrqelithAuth.Modules.Estructura.Entities;
using OrqelithAuth.Modules.Personal.Entities;
using OrqelithAuth.Modules.Flujos.Entities;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.EmailSecurity.Entities;

namespace OrqelithAuth.Core;

// IdentityDbContext ya expone Users, Roles, UserRoles, UserClaims,
// UserLogins, UserTokens y RoleClaims. No duplicarlos con 'new DbSet'.
public sealed class AuthDbContext : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Organizacion> Organizaciones => Set<Organizacion>();
    public DbSet<Membresia> Membresias => Set<Membresia>();
    public DbSet<OrganizacionModulo> ModulosOrganizacion => Set<OrganizacionModulo>();
    public DbSet<UnidadOrganizacional> UnidadesOrganizacionales => Set<UnidadOrganizacional>();
    public DbSet<AsignacionSucursal> AsignacionesSucursal => Set<AsignacionSucursal>();
    public DbSet<EspacioPersonal> EspaciosPersonales => Set<EspacioPersonal>();
    public DbSet<ReglaFlujo> ReglasFlujo => Set<ReglaFlujo>();
    public DbSet<SolicitudFlujo> SolicitudesFlujo => Set<SolicitudFlujo>();
    public DbSet<AuditEvent> EventosAuditoria => Set<AuditEvent>();
    public DbSet<PasswordRecoveryRequest> PasswordRecoveryRequests => Set<PasswordRecoveryRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Identity requiere conservar sus mapeos y la semilla de roles.
        AuthIdentityModel.Apply(modelBuilder);
        modelBuilder.Entity<PasswordRecoveryRequest>(e =>
        {
            e.ToTable("PasswordRecoveryRequest");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ProtectedEmail).IsRequired().HasMaxLength(2048);
            e.HasIndex(x => new { x.AvailableUtc, x.CreatedUtc, x.Id });
            e.HasIndex(x => x.ExpiresUtc);
        });
        modelBuilder.Entity<Organizacion>(e =>
        {
            e.HasIndex(x => new
            {
                x.Pais,
                x.TipoIdentificacion,
                x.NumeroIdentificacion
            })
                .IsUnique().HasDatabaseName("UX_Organizacion_IDENTIFICACION")
                .HasFilter("[PAIS] IS NOT NULL AND [TIPO_IDENTIFICACION] IS NOT NULL AND [NUMERO_IDENTIFICACION] IS NOT NULL");
        });
        modelBuilder.Entity<OrganizacionModulo>(e =>
        {
            e.HasKey(x => new
            {
                x.OrganizacionId,
                x.ModuloCodigo
            });
            e.HasOne<Organizacion>().WithMany().HasForeignKey(x => x.OrganizacionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<UnidadOrganizacional>(e =>
        {
            e.HasAlternateKey(x => new
            {
                x.OrganizacionId,
                x.Id
            });
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.Tipo,
                x.Codigo
            }).IsUnique().HasDatabaseName("IX_UnidadOrganizacional_ORGANIZACION_ID_TIPO_CODIGO");
            e.HasOne<Organizacion>().WithMany().HasForeignKey(x => x.OrganizacionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AsignacionSucursal>(e =>
        {
            e.HasKey(x => new
            {
                x.OrganizacionId,
                x.UsuarioId,
                x.SucursalId
            });
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.SucursalId
            });
            e.HasOne<Membresia>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.UsuarioId
            }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UnidadOrganizacional>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.SucursalId
            })
                .HasPrincipalKey(x => new
                {
                    x.OrganizacionId,
                    x.Id
                }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<EspacioPersonal>(e =>
        {
            e.HasIndex(x => x.UsuarioId).IsUnique().HasDatabaseName("UX_EspacioPersonal_USUARIO_ID");
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Membresia>(e =>
        {
            e.HasKey(x => new
            {
                x.OrganizacionId,
                x.UsuarioId
            });
            e.HasOne(x => x.Organizacion).WithMany().HasForeignKey(x => x.OrganizacionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.UsuarioId);
        });
        modelBuilder.Entity<ReglaFlujo>(e =>
        {
            e.HasKey(x => new
            {
                x.OrganizacionId,
                x.Codigo
            });
            e.ToTable("ReglaFlujo", t => t.HasCheckConstraint("CK_ReglaFlujo_ETAPAS", "[SEGUNDO_RESPONSABLE_ID] IS NULL OR [SEGUNDO_RESPONSABLE_ID] <> [RESPONSABLE_ID]"));
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.SegundoResponsableId
            });
            e.HasOne<Membresia>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.SegundoResponsableId
            }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.ResponsableId
            });
            e.HasOne<Membresia>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.ResponsableId
            }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SolicitudFlujo>(e =>
        {
            e.HasKey(x => new
            {
                x.OrganizacionId,
                x.Id
            });
            e.ToTable("SolicitudFlujo", t =>
            {
                t.HasCheckConstraint("CK_SolicitudFlujo_ETAPAS", "([SIGUIENTE_RESPONSABLE_ID] IS NULL OR ([SIGUIENTE_RESPONSABLE_ID] <> [SOLICITANTE_ID] AND [SIGUIENTE_RESPONSABLE_ID] <> [RESPONSABLE_ID] AND [PRIMER_APROBADOR_ID] IS NULL AND [ESTADO] <> 'aprobada')) AND ([PRIMER_APROBADOR_ID] IS NULL OR ([PRIMER_APROBADOR_ID] <> [SOLICITANTE_ID] AND [PRIMER_APROBADOR_ID] <> [RESPONSABLE_ID]))");
                t.HasCheckConstraint("CK_SolicitudFlujo_ESTADO", "[ESTADO] IN ('pendiente','aprobada','rechazada','cancelada')");
                t.HasCheckConstraint("CK_SolicitudFlujo_SEPARACION", "[SOLICITANTE_ID] <> [RESPONSABLE_ID]");
                t.HasCheckConstraint("CK_SolicitudFlujo_RESOLUCION", "([ESTADO] = 'pendiente' AND [RESUELTA_UTC] IS NULL AND [RESUELTA_POR] IS NULL AND [MOTIVO_RESOLUCION] IS NULL) OR ([ESTADO] <> 'pendiente' AND [RESUELTA_UTC] IS NOT NULL AND [RESUELTA_POR] IS NOT NULL AND [MOTIVO_RESOLUCION] IS NOT NULL AND ([ESTADO] = 'cancelada' OR [RESUELTA_POR] = [RESPONSABLE_ID]))");
            });
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.SiguienteResponsableId
            });
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.PrimerAprobadorId
            });
            e.HasOne<Membresia>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.SiguienteResponsableId
            }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Membresia>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.PrimerAprobadorId
            }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.ReglaCodigo
            });
            e.HasIndex(x => x.SolicitanteId);
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.CreadaUtc,
                x.Id
            });
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.SolicitanteId,
                x.CreadaUtc
            });
            e.HasIndex(x => new
            {
                x.OrganizacionId,
                x.ResponsableId,
                x.CreadaUtc
            });
            e.HasOne<ReglaFlujo>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.ReglaCodigo
            }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Membresia>().WithMany().HasForeignKey(x => new
            {
                x.OrganizacionId,
                x.ResponsableId
            }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.SolicitanteId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
