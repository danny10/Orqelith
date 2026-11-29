using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithCobros.Migrations;

public partial class ConcurrenciaCobros : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(
            name: "ROW_VERSION",
            table: "Cobro",
            type: "rowversion",
            rowVersion: true,
            nullable: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ROW_VERSION", table: "Cobro");
    }
}
