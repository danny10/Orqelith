using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithClientes.Migrations;

public partial class CanonicalDocumentIdentity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "DOCUMENTO_NORMALIZADO", table: "Persona", type: "nvarchar(30)",
            maxLength: 30, nullable: true, computedColumnSql: "CONVERT(nvarchar(30), CASE WHEN UPPER([TIPO_DOCUMENTO] COLLATE Latin1_General_100_BIN2) IN (N'CC', N'CE', N'PPT', N'DNI', N'CURP', N'NIT') THEN UPPER(REPLACE(REPLACE(REPLACE([NUMERO_DOCUMENTO] COLLATE Latin1_General_100_BIN2, N' ', N''), N'.', N''), N'-', N'')) ELSE [NUMERO_DOCUMENTO] END) COLLATE DATABASE_DEFAULT", stored: true);
        // Abort the transaction before introducing a uniqueness rule if legacy data would collide.
        // No document, organization, or customer is rewritten or merged.
        migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [Persona] WHERE [ORGANIZACION_ID] IS NOT NULL
            GROUP BY [ORGANIZACION_ID], [TIPO_DOCUMENTO], [DOCUMENTO_NORMALIZADO] HAVING COUNT_BIG(*) > 1)
            THROW 51050, 'Document equivalence collision. Review legacy records before applying.', 1;");
        migrationBuilder.AddCheckConstraint(name: "CK_Persona_DOCUMENTO_NORMALIZADO", table: "Persona",
            sql: "NOT (UPPER([TIPO_DOCUMENTO] COLLATE Latin1_General_100_BIN2) IN (N'CC', N'CE', N'PPT', N'DNI', N'CURP', N'NIT')) OR (LEN([DOCUMENTO_NORMALIZADO]) BETWEEN 1 AND 30 AND [DOCUMENTO_NORMALIZADO] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Z0-9]%')");
        migrationBuilder.CreateIndex(name: "IX_Persona_ORG_DOCUMENTO_NORMALIZADO", table: "Persona",
            columns: new[] { "ORGANIZACION_ID", "TIPO_DOCUMENTO", "DOCUMENTO_NORMALIZADO" }, unique: true,
            filter: "[ORGANIZACION_ID] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Persona_ORG_DOCUMENTO_NORMALIZADO", table: "Persona");
        migrationBuilder.DropCheckConstraint(name: "CK_Persona_DOCUMENTO_NORMALIZADO", table: "Persona");
        migrationBuilder.DropColumn(name: "DOCUMENTO_NORMALIZADO", table: "Persona");
    }
}
