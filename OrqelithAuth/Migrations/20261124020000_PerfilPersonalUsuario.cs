using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;
public partial class PerfilPersonalUsuario : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "PRIMER_NOMBRE", table: "Usuario", type: "nvarchar(60)", maxLength: 60, nullable: true);
        migrationBuilder.AddColumn<string>(name: "SEGUNDO_NOMBRE", table: "Usuario", type: "nvarchar(60)", maxLength: 60, nullable: true);
        migrationBuilder.AddColumn<string>(name: "PRIMER_APELLIDO", table: "Usuario", type: "nvarchar(60)", maxLength: 60, nullable: true);
        migrationBuilder.AddColumn<string>(name: "SEGUNDO_APELLIDO", table: "Usuario", type: "nvarchar(60)", maxLength: 60, nullable: true);
        migrationBuilder.AddColumn<string>(name: "PAIS_DOCUMENTO", table: "Usuario", type: "nvarchar(2)", maxLength: 2, nullable: true);
        migrationBuilder.AddColumn<string>(name: "TIPO_DOCUMENTO", table: "Usuario", type: "nvarchar(20)", maxLength: 20, nullable: true);
        migrationBuilder.AddColumn<string>(name: "NUMERO_DOCUMENTO", table: "Usuario", type: "nvarchar(50)", maxLength: 50, nullable: true);
        migrationBuilder.AddColumn<string>(name: "SEXO", table: "Usuario", type: "nvarchar(20)", maxLength: 20, nullable: true);
        migrationBuilder.AddColumn<DateOnly>(name: "FECHA_NACIMIENTO", table: "Usuario", type: "date", nullable: true);
        migrationBuilder.AddColumn<string>(name: "PAIS_RESIDENCIA", table: "Usuario", type: "nvarchar(2)", maxLength: 2, nullable: true);
        migrationBuilder.AddColumn<string>(name: "DEPARTAMENTO", table: "Usuario", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<string>(name: "CIUDAD", table: "Usuario", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<string>(name: "DIRECCION", table: "Usuario", type: "nvarchar(250)", maxLength: 250, nullable: true);
        migrationBuilder.CreateIndex(name: "IX_Usuario_Documento", table: "Usuario", columns: new[] { "PAIS_DOCUMENTO", "TIPO_DOCUMENTO", "NUMERO_DOCUMENTO" }, unique: true, filter: "[PAIS_DOCUMENTO] IS NOT NULL AND [TIPO_DOCUMENTO] IS NOT NULL AND [NUMERO_DOCUMENTO] IS NOT NULL");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Usuario_Documento", table: "Usuario");
        migrationBuilder.DropColumn(name: "DIRECCION", table: "Usuario");
        migrationBuilder.DropColumn(name: "CIUDAD", table: "Usuario");
        migrationBuilder.DropColumn(name: "DEPARTAMENTO", table: "Usuario");
        migrationBuilder.DropColumn(name: "PAIS_RESIDENCIA", table: "Usuario");
        migrationBuilder.DropColumn(name: "FECHA_NACIMIENTO", table: "Usuario");
        migrationBuilder.DropColumn(name: "SEXO", table: "Usuario");
        migrationBuilder.DropColumn(name: "NUMERO_DOCUMENTO", table: "Usuario");
        migrationBuilder.DropColumn(name: "TIPO_DOCUMENTO", table: "Usuario");
        migrationBuilder.DropColumn(name: "PAIS_DOCUMENTO", table: "Usuario");
        migrationBuilder.DropColumn(name: "SEGUNDO_APELLIDO", table: "Usuario");
        migrationBuilder.DropColumn(name: "PRIMER_APELLIDO", table: "Usuario");
        migrationBuilder.DropColumn(name: "SEGUNDO_NOMBRE", table: "Usuario");
        migrationBuilder.DropColumn(name: "PRIMER_NOMBRE", table: "Usuario");
    }
}
