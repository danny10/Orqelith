using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrqelithClientes.Migrations
{
    /// <inheritdoc />
    public partial class NormalizarColumnasYAgregarEmpresa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Telefono",
                table: "Persona",
                newName: "TELEFONO");

            migrationBuilder.RenameColumn(
                name: "Pais",
                table: "Persona",
                newName: "PAIS");

            migrationBuilder.RenameColumn(
                name: "Nombres",
                table: "Persona",
                newName: "NOMBRES");

            migrationBuilder.RenameColumn(
                name: "Email",
                table: "Persona",
                newName: "EMAIL");

            migrationBuilder.RenameColumn(
                name: "Direccion",
                table: "Persona",
                newName: "DIRECCION");

            migrationBuilder.RenameColumn(
                name: "Departamento",
                table: "Persona",
                newName: "DEPARTAMENTO");

            migrationBuilder.RenameColumn(
                name: "Ciudad",
                table: "Persona",
                newName: "CIUDAD");

            migrationBuilder.RenameColumn(
                name: "Apellidos",
                table: "Persona",
                newName: "APELLIDOS");

            migrationBuilder.RenameColumn(
                name: "Activo",
                table: "Persona",
                newName: "ACTIVO");

            migrationBuilder.RenameColumn(
                name: "TipoPersona",
                table: "Persona",
                newName: "TIPO_PERSONA");

            migrationBuilder.RenameColumn(
                name: "TipoDocumento",
                table: "Persona",
                newName: "TIPO_DOCUMENTO");

            migrationBuilder.RenameColumn(
                name: "RazonSocial",
                table: "Persona",
                newName: "RAZON_SOCIAL");

            migrationBuilder.RenameColumn(
                name: "NumeroDocumento",
                table: "Persona",
                newName: "NUMERO_DOCUMENTO");

            migrationBuilder.RenameColumn(
                name: "FechaCreacionUtc",
                table: "Persona",
                newName: "FECHA_CREACION_UTC");

            migrationBuilder.RenameColumn(
                name: "FechaActualizacionUtc",
                table: "Persona",
                newName: "FECHA_ACTUALIZACION_UTC");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Persona",
                newName: "PERSONA_ID");

            migrationBuilder.RenameIndex(
                name: "IX_Persona_TipoDocumento_NumeroDocumento",
                table: "Persona",
                newName: "IX_Persona_TIPO_DOCUMENTO_NUMERO_DOCUMENTO");

            migrationBuilder.CreateTable(
                name: "Empresa",
                columns: table => new
                {
                    PERSONA_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NOMBRE_COMERCIAL = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    REPRESENTANTE_LEGAL = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: true),
                    ACTIVIDAD_ECONOMICA_CIIU = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    MATRICULA_MERCANTIL = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DIGITO_VERIFICACION = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    FECHA_CREACION_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FECHA_ACTUALIZACION_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empresa", x => x.PERSONA_ID);
                    table.ForeignKey(
                        name: "FK_Empresa_Persona_PERSONA_ID",
                        column: x => x.PERSONA_ID,
                        principalTable: "Persona",
                        principalColumn: "PERSONA_ID",
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Empresa");

            migrationBuilder.RenameColumn(
                name: "TELEFONO",
                table: "Persona",
                newName: "Telefono");

            migrationBuilder.RenameColumn(
                name: "PAIS",
                table: "Persona",
                newName: "Pais");

            migrationBuilder.RenameColumn(
                name: "NOMBRES",
                table: "Persona",
                newName: "Nombres");

            migrationBuilder.RenameColumn(
                name: "EMAIL",
                table: "Persona",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "DIRECCION",
                table: "Persona",
                newName: "Direccion");

            migrationBuilder.RenameColumn(
                name: "DEPARTAMENTO",
                table: "Persona",
                newName: "Departamento");

            migrationBuilder.RenameColumn(
                name: "CIUDAD",
                table: "Persona",
                newName: "Ciudad");

            migrationBuilder.RenameColumn(
                name: "APELLIDOS",
                table: "Persona",
                newName: "Apellidos");

            migrationBuilder.RenameColumn(
                name: "ACTIVO",
                table: "Persona",
                newName: "Activo");

            migrationBuilder.RenameColumn(
                name: "TIPO_PERSONA",
                table: "Persona",
                newName: "TipoPersona");

            migrationBuilder.RenameColumn(
                name: "TIPO_DOCUMENTO",
                table: "Persona",
                newName: "TipoDocumento");

            migrationBuilder.RenameColumn(
                name: "RAZON_SOCIAL",
                table: "Persona",
                newName: "RazonSocial");

            migrationBuilder.RenameColumn(
                name: "NUMERO_DOCUMENTO",
                table: "Persona",
                newName: "NumeroDocumento");

            migrationBuilder.RenameColumn(
                name: "FECHA_CREACION_UTC",
                table: "Persona",
                newName: "FechaCreacionUtc");

            migrationBuilder.RenameColumn(
                name: "FECHA_ACTUALIZACION_UTC",
                table: "Persona",
                newName: "FechaActualizacionUtc");

            migrationBuilder.RenameColumn(
                name: "PERSONA_ID",
                table: "Persona",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_Persona_TIPO_DOCUMENTO_NUMERO_DOCUMENTO",
                table: "Persona",
                newName: "IX_Persona_TipoDocumento_NumeroDocumento");
        }
    }
}
