using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithAuth.Core;

#nullable disable
namespace OrqelithAuth.Migrations;

[DbContext(typeof(AuthDbContext))]
[Migration("20261123010000_DuracionSesiones")]
public sealed class DuracionSesiones : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Nullable: sesiones anteriores no se validan contra esta politica; nuevo login obligatorio.
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "INICIO_SESION_UTC", table: "RefreshToken", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ULTIMA_ACTIVIDAD_UTC", table: "RefreshToken", type: "datetimeoffset", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ULTIMA_ACTIVIDAD_UTC", table: "RefreshToken");
        migrationBuilder.DropColumn(name: "INICIO_SESION_UTC", table: "RefreshToken");
    }
}
