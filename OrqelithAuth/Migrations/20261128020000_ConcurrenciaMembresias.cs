using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithAuth.Migrations;

public partial class ConcurrenciaMembresias : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(
            name: "ROW_VERSION",
            table: "Membresia",
            type: "rowversion",
            rowVersion: true,
            nullable: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ROW_VERSION", table: "Membresia");
    }
}
