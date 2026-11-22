using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithAuth.Core;
#nullable disable
namespace OrqelithAuth.Migrations;
[DbContext(typeof(AuthDbContext))]
[Migration("20261121030000_OrganizacionesRolesYContextos")]
public sealed class OrganizacionesRolesYContextos : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>("ORGANIZACION_ID", "RefreshToken", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>("MFA_VERIFICADA_UTC", "RefreshToken", type: "datetimeoffset", nullable: true);
        migrationBuilder.CreateTable("Organizacion", columns: t => new
        {
            ORGANIZACION_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            NOMBRE = t.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
            ACTIVA = t.Column<bool>(type: "bit", nullable: false),
            CREADA_UTC = t.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: t => t.PrimaryKey("PK_Organizacion", x => x.ORGANIZACION_ID));
        migrationBuilder.CreateTable("Membresia", columns: t => new
        {
            ORGANIZACION_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            USUARIO_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ROL = t.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            PERMISOS = t.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
            ACTIVA = t.Column<bool>(type: "bit", nullable: false)
        }, constraints: t => {
            t.PrimaryKey("PK_Membresia", x => new { x.ORGANIZACION_ID, x.USUARIO_ID });
            t.ForeignKey("FK_Membresia_Organizacion_ORGANIZACION_ID", x => x.ORGANIZACION_ID,
                "Organizacion", "ORGANIZACION_ID", onDelete: ReferentialAction.Restrict);
            t.ForeignKey("FK_Membresia_Usuario_USUARIO_ID", x => x.USUARIO_ID,
                "Usuario", "USUARIO_ID", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_Membresia_USUARIO_ID", "Membresia", "USUARIO_ID");
        migrationBuilder.CreateTable("AuditoriaAuth", columns: t => new
        {
            AUDITORIA_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ACTOR_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: true),
            ORGANIZACION_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: true),
            ACCION = t.Column<string>(type: "nvarchar(90)", maxLength: 90, nullable: false),
            REFERENCIA = t.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            CREADA_UTC = t.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: t => t.PrimaryKey("PK_AuditoriaAuth", x => x.AUDITORIA_ID));
        // SQL explicito: esta migracion fue escrita manualmente sin TargetModel.
        // InsertData requiere mapeos en ese modelo de destino y falla al generarse el SQL.
        // El SQL conserva los IDs estables usados por Identity y no sobrescribe roles existentes.
        migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [Rol]
    WHERE ([ROL_ID] = 'a4444444-4444-4444-8444-444444444444' AND [NORMALIZED_NAME] <> N'ADMINISTRADORGLOBAL')
       OR ([NORMALIZED_NAME] = N'ADMINISTRADORGLOBAL' AND [ROL_ID] <> 'a4444444-4444-4444-8444-444444444444')
       OR ([ROL_ID] = 'a5555555-5555-4555-8555-555555555555' AND [NORMALIZED_NAME] <> N'ADMINISTRADOREMPRESA')
       OR ([NORMALIZED_NAME] = N'ADMINISTRADOREMPRESA' AND [ROL_ID] <> 'a5555555-5555-4555-8555-555555555555')
)
BEGIN
    THROW 51001, 'Conflicto en los identificadores o nombres de roles administrativos.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM [Rol] WHERE [ROL_ID] = 'a4444444-4444-4444-8444-444444444444')
BEGIN
    INSERT INTO [Rol] ([ROL_ID], [NAME], [NORMALIZED_NAME], [CONCURRENCY_STAMP])
    VALUES ('a4444444-4444-4444-8444-444444444444', N'AdministradorGlobal', N'ADMINISTRADORGLOBAL', N'role-admin-global-v1');
END;

IF NOT EXISTS (SELECT 1 FROM [Rol] WHERE [ROL_ID] = 'a5555555-5555-4555-8555-555555555555')
BEGIN
    INSERT INTO [Rol] ([ROL_ID], [NAME], [NORMALIZED_NAME], [CONCURRENCY_STAMP])
    VALUES ('a5555555-5555-4555-8555-555555555555', N'AdministradorEmpresa', N'ADMINISTRADOREMPRESA', N'role-admin-empresa-v1');
END;
");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // No eliminar roles asignados a usuarios al revertir la migracion.
        migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [UsuarioRol]
    WHERE [ROL_ID] IN (
        'a4444444-4444-4444-8444-444444444444',
        'a5555555-5555-4555-8555-555555555555'
    )
)
BEGIN
    THROW 51002, 'No se puede revertir: existen usuarios con roles administrativos asignados.', 1;
END;
DELETE FROM [Rol]
WHERE ([ROL_ID] = 'a4444444-4444-4444-8444-444444444444' AND [NORMALIZED_NAME] = N'ADMINISTRADORGLOBAL')
   OR ([ROL_ID] = 'a5555555-5555-4555-8555-555555555555' AND [NORMALIZED_NAME] = N'ADMINISTRADOREMPRESA');
");
        migrationBuilder.DropTable("AuditoriaAuth");
        migrationBuilder.DropTable("Membresia");
        migrationBuilder.DropTable("Organizacion");
        migrationBuilder.DropColumn("ORGANIZACION_ID", "RefreshToken");
        migrationBuilder.DropColumn("MFA_VERIFICADA_UTC", "RefreshToken");
    }
}
