using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithClientes.Core;
#nullable disable
namespace OrqelithClientes.Migrations;
[DbContext(typeof(ClientesDbContext))]
[Migration("20261122010000_IndicesListadosYAuditoria")]
public sealed class IndicesListadosYAuditoria : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Persona_ORG_FECHA_ID", table: "Persona", columns: new[] { "ORGANIZACION_ID", "FECHA_CREACION_UTC", "PERSONA_ID" });
        migrationBuilder.CreateIndex(
            name: "IX_AuditoriaOperaciones_ORG_FECHA_ID", table: "AuditoriaOperaciones", columns: new[] { "ORGANIZACION_ID", "FECHA_UTC", "AUDITORIA_ID" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_AuditoriaOperaciones_ORG_FECHA_ID", table: "AuditoriaOperaciones");
        migrationBuilder.DropIndex(name: "IX_Persona_ORG_FECHA_ID", table: "Persona");
    }
}
