using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithAuth.Migrations;

public partial class InformacionOrganizacionesYAuditoria : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "CONTEXTO_ID", table: "RefreshToken", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<string>(name: "RAZON_SOCIAL", table: "Organizacion", type: "nvarchar(250)", maxLength: 250, nullable: true);
        migrationBuilder.AddColumn<string>(name: "NOMBRE_COMERCIAL", table: "Organizacion", type: "nvarchar(180)", maxLength: 180, nullable: true);
        migrationBuilder.AddColumn<string>(name: "TIPO_IDENTIFICACION", table: "Organizacion", type: "nvarchar(20)", maxLength: 20, nullable: true);
        migrationBuilder.AddColumn<string>(name: "NUMERO_IDENTIFICACION", table: "Organizacion", type: "nvarchar(50)", maxLength: 50, nullable: true);
        migrationBuilder.AddColumn<string>(name: "CORREO_CORPORATIVO", table: "Organizacion", type: "nvarchar(256)", maxLength: 256, nullable: true);
        migrationBuilder.AddColumn<string>(name: "TELEFONO", table: "Organizacion", type: "nvarchar(30)", maxLength: 30, nullable: true);
        migrationBuilder.AddColumn<string>(name: "SITIO_WEB", table: "Organizacion", type: "nvarchar(500)", maxLength: 500, nullable: true);
        migrationBuilder.AddColumn<string>(name: "PAIS", table: "Organizacion", type: "nvarchar(2)", maxLength: 2, nullable: true);
        migrationBuilder.AddColumn<string>(name: "DEPARTAMENTO", table: "Organizacion", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<string>(name: "CIUDAD", table: "Organizacion", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<string>(name: "DIRECCION", table: "Organizacion", type: "nvarchar(250)", maxLength: 250, nullable: true);
        migrationBuilder.AddColumn<string>(name: "CODIGO_POSTAL", table: "Organizacion", type: "nvarchar(20)", maxLength: 20, nullable: true);
        migrationBuilder.AddColumn<string>(name: "REPRESENTANTE_LEGAL", table: "Organizacion", type: "nvarchar(180)", maxLength: 180, nullable: true);
        migrationBuilder.AddColumn<string>(name: "LOGOTIPO_URL", table: "Organizacion", type: "nvarchar(500)", maxLength: 500, nullable: true);
        migrationBuilder.AddColumn<string>(name: "MONEDA", table: "Organizacion", type: "nvarchar(3)", maxLength: 3, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ZONA_HORARIA", table: "Organizacion", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<string>(name: "IDIOMA", table: "Organizacion", type: "nvarchar(10)", maxLength: 10, nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "ACTUALIZADA_UTC", table: "Organizacion", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "DESACTIVADA_UTC", table: "Organizacion", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<Guid>(name: "DESACTIVADA_POR", table: "Organizacion", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<string>(name: "MOTIVO_DESACTIVACION", table: "Organizacion", type: "nvarchar(500)", maxLength: 500, nullable: true);
        migrationBuilder.AddColumn<byte[]>(name: "ROW_VERSION", table: "Organizacion", type: "rowversion", rowVersion: true, nullable: false);
        migrationBuilder.AddColumn<string>(name: "ENTIDAD", table: "AuditoriaAuth", type: "nvarchar(60)", maxLength: 60, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ENTIDAD_ID", table: "AuditoriaAuth", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<string>(name: "VALORES_ANTERIORES", table: "AuditoriaAuth", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<string>(name: "VALORES_NUEVOS", table: "AuditoriaAuth", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<string>(name: "CAMPOS_MODIFICADOS", table: "AuditoriaAuth", type: "nvarchar(1000)", maxLength: 1000, nullable: true);
        migrationBuilder.AddColumn<string>(name: "MOTIVO", table: "AuditoriaAuth", type: "nvarchar(500)", maxLength: 500, nullable: true);
        migrationBuilder.AddColumn<string>(name: "TRANSACTION_ID", table: "AuditoriaAuth", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.CreateIndex(name: "UX_Organizacion_IDENTIFICACION", table: "Organizacion",
            columns: new[] { "PAIS", "TIPO_IDENTIFICACION", "NUMERO_IDENTIFICACION" }, unique: true,
            filter: "[PAIS] IS NOT NULL AND [TIPO_IDENTIFICACION] IS NOT NULL AND [NUMERO_IDENTIFICACION] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CONTEXTO_ID", table: "RefreshToken");
        migrationBuilder.DropIndex(name: "UX_Organizacion_IDENTIFICACION", table: "Organizacion");
        migrationBuilder.DropColumn(name: "TRANSACTION_ID", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "MOTIVO", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "CAMPOS_MODIFICADOS", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "VALORES_NUEVOS", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "VALORES_ANTERIORES", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "ENTIDAD_ID", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "ENTIDAD", table: "AuditoriaAuth");
        migrationBuilder.DropColumn(name: "ROW_VERSION", table: "Organizacion");
        migrationBuilder.DropColumn(name: "MOTIVO_DESACTIVACION", table: "Organizacion");
        migrationBuilder.DropColumn(name: "DESACTIVADA_POR", table: "Organizacion");
        migrationBuilder.DropColumn(name: "DESACTIVADA_UTC", table: "Organizacion");
        migrationBuilder.DropColumn(name: "ACTUALIZADA_UTC", table: "Organizacion");
        migrationBuilder.DropColumn(name: "IDIOMA", table: "Organizacion");
        migrationBuilder.DropColumn(name: "ZONA_HORARIA", table: "Organizacion");
        migrationBuilder.DropColumn(name: "MONEDA", table: "Organizacion");
        migrationBuilder.DropColumn(name: "LOGOTIPO_URL", table: "Organizacion");
        migrationBuilder.DropColumn(name: "REPRESENTANTE_LEGAL", table: "Organizacion");
        migrationBuilder.DropColumn(name: "CODIGO_POSTAL", table: "Organizacion");
        migrationBuilder.DropColumn(name: "DIRECCION", table: "Organizacion");
        migrationBuilder.DropColumn(name: "CIUDAD", table: "Organizacion");
        migrationBuilder.DropColumn(name: "DEPARTAMENTO", table: "Organizacion");
        migrationBuilder.DropColumn(name: "PAIS", table: "Organizacion");
        migrationBuilder.DropColumn(name: "SITIO_WEB", table: "Organizacion");
        migrationBuilder.DropColumn(name: "TELEFONO", table: "Organizacion");
        migrationBuilder.DropColumn(name: "CORREO_CORPORATIVO", table: "Organizacion");
        migrationBuilder.DropColumn(name: "NUMERO_IDENTIFICACION", table: "Organizacion");
        migrationBuilder.DropColumn(name: "TIPO_IDENTIFICACION", table: "Organizacion");
        migrationBuilder.DropColumn(name: "NOMBRE_COMERCIAL", table: "Organizacion");
        migrationBuilder.DropColumn(name: "RAZON_SOCIAL", table: "Organizacion");
    }
}
