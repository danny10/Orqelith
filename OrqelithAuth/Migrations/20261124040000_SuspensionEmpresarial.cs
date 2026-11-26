using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;
public partial class SuspensionEmpresarial : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<bool>(name: "SUSPENDIDO_POR_ORGANIZACION", table: "Usuario", type: "bit", nullable: false, defaultValue: false);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(name: "SUSPENDIDO_POR_ORGANIZACION", table: "Usuario");
}
