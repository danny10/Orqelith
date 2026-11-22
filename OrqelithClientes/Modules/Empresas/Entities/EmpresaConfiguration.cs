using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OrqelithClientes.Modules.Empresas.Entities;

public sealed class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> entity)
    {
        entity.ToTable("Empresa");
        entity.HasKey(e => e.PersonaId);
        entity.HasOne(e => e.Persona)
            .WithOne()
            .HasForeignKey<Empresa>(e => e.PersonaId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.Property(e => e.NombreComercial).HasMaxLength(240);
        entity.Property(e => e.RepresentanteLegal).HasMaxLength(180);
        entity.Property(e => e.ActividadEconomicaCiiu).HasMaxLength(10);
        entity.Property(e => e.MatriculaMercantil).HasMaxLength(50);
        entity.Property(e => e.DigitoVerificacion).HasMaxLength(1);
    }
}
