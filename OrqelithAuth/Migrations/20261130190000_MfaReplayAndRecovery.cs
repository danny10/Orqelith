using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithAuth.Migrations;

public partial class MfaReplayAndRecovery : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "MFA_REPLAY_STATE", table: "Usuario", type: "nvarchar(4000)", maxLength: 4000, nullable: true);
        migrationBuilder.AddColumn<string>(name: "MFA_RECOVERY_HASHES", table: "Usuario", type: "nvarchar(1000)", maxLength: 1000, nullable: true);
        // Remove only the now-forbidden grant; do not modify other membership permissions.
        migrationBuilder.Sql(@"
            UPDATE m SET [PERMISOS] = COALESCE(p.[Remaining], N'')
            FROM [Membresia] m
            CROSS APPLY (SELECT STRING_AGG(TRIM(value), N',') WITHIN GROUP (ORDER BY TRIM(value)) AS [Remaining]
                         FROM STRING_SPLIT(m.[PERMISOS], N',')
                         WHERE TRIM(value) <> N'clientes.read' AND TRIM(value) <> N'') p
            WHERE m.[ROL] IN (N'Operador', N'Consulta') AND EXISTS
                (SELECT 1 FROM STRING_SPLIT(m.[PERMISOS], N',') WHERE TRIM(value) = N'clientes.read');");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "MFA_REPLAY_STATE", table: "Usuario");
        migrationBuilder.DropColumn(name: "MFA_RECOVERY_HASHES", table: "Usuario");
        // Deliberately do not re-grant forbidden permissions. Restore an approved backup if needed.
    }
}
