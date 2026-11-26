using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Core;

// IdentityDbContext ya expone Users, Roles, UserRoles, UserClaims,
// UserLogins, UserTokens y RoleClaims. No duplicarlos con 'new DbSet'.
public sealed class AuthDbContext : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Organizacion> Organizaciones => Set<Organizacion>();
    public DbSet<Membresia> Membresias => Set<Membresia>();
    public DbSet<AuditEvent> EventosAuditoria => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Identity requiere conservar sus mapeos y la semilla de roles.
        AuthIdentityModel.Apply(modelBuilder);
        modelBuilder.Entity<Organizacion>(e =>
        {
            e.HasIndex(x => new { x.Pais, x.TipoIdentificacion, x.NumeroIdentificacion })
                .IsUnique().HasDatabaseName("UX_Organizacion_IDENTIFICACION")
                .HasFilter("[PAIS] IS NOT NULL AND [TIPO_IDENTIFICACION] IS NOT NULL AND [NUMERO_IDENTIFICACION] IS NOT NULL");
        });
        modelBuilder.Entity<Membresia>(e =>
        {
            e.HasKey(x => new { x.OrganizacionId, x.UsuarioId });
            e.HasOne(x => x.Organizacion).WithMany().HasForeignKey(x => x.OrganizacionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.UsuarioId);
        });
    }
}
