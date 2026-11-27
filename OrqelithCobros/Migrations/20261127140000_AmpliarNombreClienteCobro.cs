using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithCobros.Migrations;

public partial class AmpliarNombreClienteCobro : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "NOMBRE_CLIENTE",
            table: "Cobro",
            type: "nvarchar(241)",
            maxLength: 241,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(240)",
            oldMaxLength: 240);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // No reducir la columna si algún nombre ya necesita más de 240 unidades UTF-16.
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM [Cobro] WHERE DATALENGTH([NOMBRE_CLIENTE]) > 480)
                THROW 51004, 'No es posible revertir: existen nombres de cliente mayores a 240.', 1;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "NOMBRE_CLIENTE",
            table: "Cobro",
            type: "nvarchar(240)",
            maxLength: 240,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(241)",
            oldMaxLength: 241);
    }
}
