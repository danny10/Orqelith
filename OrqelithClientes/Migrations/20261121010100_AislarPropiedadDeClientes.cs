using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithClientes.Core;

#nullable disable
namespace OrqelithClientes.Migrations;

// Migración manual no destructiva: los registros previos quedan sin propietario (NULL)
// y se ocultan a todos los usuarios hasta su asignación verificada por el operador.
[DbContext(typeof(ClientesDbContext))]
[Migration("20261121010100_AislarPropiedadDeClientes")]
public sealed class AislarPropiedadDeClientes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "PROPIETARIO_USUARIO_ID", table: "Persona", type: "uniqueidentifier", nullable: true);
        migrationBuilder.DropIndex(name: "IX_Persona_TIPO_DOCUMENTO_NUMERO_DOCUMENTO", table: "Persona");
        migrationBuilder.CreateIndex(
            name: "IX_Persona_PROPIETARIO_DOCUMENTO", table: "Persona",
            columns: new[] { "PROPIETARIO_USUARIO_ID", "TIPO_DOCUMENTO", "NUMERO_DOCUMENTO" },
            unique: true, filter: "[PROPIETARIO_USUARIO_ID] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // La reversión solo es segura si el esquema antiguo acepta los documentos repetidos.
        // El operador debe revisar la unicidad global antes del downgrade.
        migrationBuilder.DropIndex(name: "IX_Persona_PROPIETARIO_DOCUMENTO", table: "Persona");
        migrationBuilder.DropColumn(name: "PROPIETARIO_USUARIO_ID", table: "Persona");
        migrationBuilder.CreateIndex(
            name: "IX_Persona_TIPO_DOCUMENTO_NUMERO_DOCUMENTO", table: "Persona",
            columns: new[] { "TIPO_DOCUMENTO", "NUMERO_DOCUMENTO" }, unique: true);
    }
}
