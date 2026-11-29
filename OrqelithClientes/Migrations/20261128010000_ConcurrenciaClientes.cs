using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithClientes.Migrations;

public partial class ConcurrenciaClientes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(
            name: "ROW_VERSION",
            table: "Empresa",
            type: "rowversion",
            rowVersion: true,
            nullable: false);
        migrationBuilder.AddColumn<byte[]>(
            name: "ROW_VERSION",
            table: "Persona",
            type: "rowversion",
            rowVersion: true,
            nullable: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ROW_VERSION", table: "Persona");
        migrationBuilder.DropColumn(name: "ROW_VERSION", table: "Empresa");
    }
}
