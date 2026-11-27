using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class CuentasPersonales : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<bool>(name: "CUENTA_PERSONAL", table: "Usuario", type: "bit", nullable: false, defaultValue: false);
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "CUENTA_PERSONAL", table: "Usuario");
}
