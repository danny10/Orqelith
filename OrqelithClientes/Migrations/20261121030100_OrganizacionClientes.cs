using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithClientes.Core;
#nullable disable
namespace OrqelithClientes.Migrations;
[DbContext(typeof(ClientesDbContext))]
[Migration("20261121030100_OrganizacionClientes")]
public sealed class OrganizacionClientes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>("ORGANIZACION_ID", "Persona", type: "uniqueidentifier", nullable: true);
        migrationBuilder.DropIndex("IX_Persona_PROPIETARIO_DOCUMENTO", "Persona");
        migrationBuilder.CreateIndex("IX_Persona_ORG_DOCUMENTO", "Persona",
            new[] { "ORGANIZACION_ID", "TIPO_DOCUMENTO", "NUMERO_DOCUMENTO" }, unique: true,
            filter: "[ORGANIZACION_ID] IS NOT NULL");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Persona_ORG_DOCUMENTO", "Persona");
        migrationBuilder.DropColumn("ORGANIZACION_ID", "Persona");
        migrationBuilder.CreateIndex("IX_Persona_PROPIETARIO_DOCUMENTO", "Persona",
            new[] { "PROPIETARIO_USUARIO_ID", "TIPO_DOCUMENTO", "NUMERO_DOCUMENTO" }, unique: true,
            filter: "[PROPIETARIO_USUARIO_ID] IS NOT NULL");
    }
}
