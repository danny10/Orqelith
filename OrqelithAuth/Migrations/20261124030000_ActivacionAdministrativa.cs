using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;
public partial class ActivacionAdministrativa : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(name: "ACTIVACION_ADMINISTRATIVA", table: "Usuario", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>(name: "CAMBIO_CONTRASENA_PENDIENTE", table: "Usuario", type: "bit", nullable: false, defaultValue: false);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CAMBIO_CONTRASENA_PENDIENTE", table: "Usuario");
        migrationBuilder.DropColumn(name: "ACTIVACION_ADMINISTRATIVA", table: "Usuario");
    }
}
