# Matriz de rutas HTTP y Postman

Para reglas de negocio, permisos y DTO, consulta [contratos API](API.es.md).

Inventario de rutas HTTP y correspondencias con la colección Postman. Los controladores y DTO vigentes son la fuente de verdad; SignalR y herramientas offline no son rutas REST.

| Service | HTTP | Route | Controller / source | Postman |
|---|---|---|---|---|
| authUrl | DELETE | `/api/auth/sessions/{sid:guid}` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 13.07 |
| authUrl | GET | `/api/auth/session/validate` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 15.10, 16.02 |
| authUrl | GET | `/api/catalogos/geografia/{pais}` | `OrqelithAuth/Modules/Geography/Controllers/GeographyController.cs` | — |
| authUrl | GET | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones/propia` | `OrqelithAuth/Modules/Asignaciones/Controllers/AsignacionSucursalController.cs` | — |
| authUrl | GET | `/api/modulos/actual` | `OrqelithAuth/Modules/Modulos/Controllers/ModulosController.cs` | 07.01, 07.06 |
| authUrl | GET | `/api/modulos/admision/{code}` | `OrqelithAuth/Modules/Modulos/Controllers/ModulosController.cs` | 07.05, 07.08 |
| authUrl | GET | `/api/organizaciones/actual` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | — |
| authUrl | GET | `/api/organizaciones/{orgId:guid}` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | 15.01, 15.13 |
| authUrl | GET | `/api/personal/espacio` | `OrqelithAuth/Modules/EspacioPersonal/Controllers/EspacioPersonalController.cs` | 09.07 |
| authUrl | GET | `/api/usuarios/me` | `OrqelithAuth/Modules/Users/Controllers/UsuariosController.cs` | 11.01 |
| authUrl | PATCH | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones/{usuarioId:guid}` | `OrqelithAuth/Modules/Asignaciones/Controllers/AsignacionSucursalController.cs` | 06.05 |
| authUrl | PATCH | `/api/estructura/unidades/{id:guid}` | `OrqelithAuth/Modules/Estructura/Controllers/EstructuraController.cs` | — |
| authUrl | PATCH | `/api/flujos/reglas` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | PATCH | `/api/modulos/{code}/admision` | `OrqelithAuth/Modules/Modulos/Controllers/ModulosController.cs` | 07.04, 07.07 |
| authUrl | PATCH | `/api/organizaciones/{orgId:guid}` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | 15.02 |
| authUrl | PATCH | `/api/organizaciones/{orgId:guid}/estado` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | — |
| authUrl | PATCH | `/api/organizaciones/{orgId:guid}/usuarios/{usuarioId:guid}` | `OrqelithAuth/Modules/Membresias/Controllers/MembresiasController.cs` | — |
| authUrl | PATCH | `/api/personal/cuentas/{id:guid}/estado` | `OrqelithAuth/Modules/Personal/Controllers/CuentasPersonalesController.cs` | — |
| authUrl | PATCH | `/api/personal/espacio` | `OrqelithAuth/Modules/EspacioPersonal/Controllers/EspacioPersonalController.cs` | 09.09 |
| authUrl | PATCH | `/api/usuarios/gestion/{org:guid}/{id:guid}` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | — |
| authUrl | PATCH | `/api/usuarios/gestion/{org:guid}/{id:guid}/membresia` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | 20.09 |
| authUrl | POST | `/api/auth/contexto/salir` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 09.01 |
| authUrl | POST | `/api/auth/contexto/{organizacionId:guid}` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 02.03, 05.10, 05.12, 12.02 |
| authUrl | POST | `/api/auth/email/confirmar` | `OrqelithAuth/Modules/EmailSecurity/Controllers/EmailSecurityController.cs` | — |
| authUrl | POST | `/api/auth/email/enviar-confirmacion` | `OrqelithAuth/Modules/EmailSecurity/Controllers/EmailSecurityController.cs` | — |
| authUrl | POST | `/api/auth/email/recuperacion/confirmar` | `OrqelithAuth/Modules/EmailSecurity/Controllers/EmailSecurityController.cs` | — |
| authUrl | POST | `/api/auth/email/recuperacion/solicitar` | `OrqelithAuth/Modules/EmailSecurity/Controllers/EmailSecurityController.cs` | 13.05 |
| authUrl | POST | `/api/auth/login` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 01.01, 01.04, 05.02, 05.04, 05.06, 05.09, 05.11, 09.04, 09.06, 17.01 |
| authUrl | POST | `/api/auth/logout` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 17.06 |
| authUrl | POST | `/api/auth/logout-all` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 13.09 |
| authUrl | POST | `/api/auth/mfa/disable` | `OrqelithAuth/Modules/MFA/Controllers/MfaController.cs` | 19.05 |
| authUrl | POST | `/api/auth/mfa/enable` | `OrqelithAuth/Modules/MFA/Controllers/MfaController.cs` | 01.03, 05.08 |
| authUrl | POST | `/api/auth/mfa/recovery-codes` | `OrqelithAuth/Modules/MFA/Controllers/MfaController.cs` | — |
| authUrl | POST | `/api/auth/mfa/setup` | `OrqelithAuth/Modules/MFA/Controllers/MfaController.cs` | 01.02, 05.07 |
| authUrl | POST | `/api/auth/password/change` | `OrqelithAuth/Modules/Password/Controllers/PasswordController.cs` | 05.03, 05.05, 09.05 |
| authUrl | POST | `/api/auth/refresh` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 13.02, 17.02, 17.05, 17.07 |
| authUrl | POST | `/api/auth/register` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 15.14 |
| authUrl | POST | `/api/auth/session/activity` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | — |
| authUrl | POST | `/api/auth/sessions` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | 01.08 |
| authUrl | POST | `/api/auth/sessions/buscar` | `OrqelithAuth/Modules/Auth/Controllers/AuthController.cs` | — |
| authUrl | POST | `/api/estructura/sucursales/propias/buscar` | `OrqelithAuth/Modules/Asignaciones/Controllers/SucursalesPropiasController.cs` | — |
| authUrl | POST | `/api/estructura/sucursales/propias/listar` | `OrqelithAuth/Modules/Asignaciones/Controllers/SucursalesPropiasController.cs` | 06.06 |
| authUrl | POST | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones/buscar` | `OrqelithAuth/Modules/Asignaciones/Controllers/AsignacionSucursalController.cs` | — |
| authUrl | POST | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones/listar` | `OrqelithAuth/Modules/Asignaciones/Controllers/AsignacionSucursalController.cs` | — |
| authUrl | POST | `/api/estructura/unidades` | `OrqelithAuth/Modules/Estructura/Controllers/EstructuraController.cs` | 06.02 |
| authUrl | POST | `/api/estructura/unidades/buscar` | `OrqelithAuth/Modules/Estructura/Controllers/EstructuraController.cs` | — |
| authUrl | POST | `/api/estructura/unidades/listar` | `OrqelithAuth/Modules/Estructura/Controllers/EstructuraController.cs` | — |
| authUrl | POST | `/api/flujos/reglas` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | 08.03 |
| authUrl | POST | `/api/flujos/reglas/buscar` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | POST | `/api/flujos/reglas/listar` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | POST | `/api/flujos/responsables/buscar` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | POST | `/api/flujos/responsables/listar` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | POST | `/api/flujos/solicitudes` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | 08.04 |
| authUrl | POST | `/api/flujos/solicitudes/buscar` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | POST | `/api/flujos/solicitudes/listar` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | — |
| authUrl | POST | `/api/organizaciones` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | 02.01, 11.07, 12.01 |
| authUrl | POST | `/api/organizaciones/auditoria/listar` | `OrqelithAuth/Modules/Auditoria/Controllers/AuditoriaController.cs` | 15.06, 20.10 |
| authUrl | POST | `/api/organizaciones/buscar` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | — |
| authUrl | POST | `/api/organizaciones/estado/impacto` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | 22.01, 22.03 |
| authUrl | POST | `/api/organizaciones/estado/lote` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | 22.02, 22.04 |
| authUrl | POST | `/api/organizaciones/listar` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | — |
| authUrl | POST | `/api/organizaciones/mias` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | — |
| authUrl | POST | `/api/organizaciones/mias/buscar` | `OrqelithAuth/Modules/Organizaciones/Controllers/OrganizacionesController.cs` | — |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios` | `OrqelithAuth/Modules/Membresias/Controllers/MembresiasController.cs` | 05.01 |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios/buscar` | `OrqelithAuth/Modules/Membresias/Controllers/MembresiasController.cs` | — |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios/listar` | `OrqelithAuth/Modules/Membresias/Controllers/MembresiasController.cs` | — |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios/{usuarioId:guid}/invitacion` | `OrqelithAuth/Modules/Membresias/Controllers/MembresiasController.cs` | — |
| authUrl | POST | `/api/personal/cuentas` | `OrqelithAuth/Modules/Personal/Controllers/CuentasPersonalesController.cs` | 09.03 |
| authUrl | POST | `/api/personal/cuentas/buscar` | `OrqelithAuth/Modules/Personal/Controllers/CuentasPersonalesController.cs` | — |
| authUrl | POST | `/api/personal/cuentas/listar` | `OrqelithAuth/Modules/Personal/Controllers/CuentasPersonalesController.cs` | — |
| authUrl | POST | `/api/personal/espacio` | `OrqelithAuth/Modules/EspacioPersonal/Controllers/EspacioPersonalController.cs` | 09.08 |
| authUrl | POST | `/api/roles` | `OrqelithAuth/Modules/Roles/Controllers/RolesController.cs` | — |
| authUrl | POST | `/api/roles/buscar` | `OrqelithAuth/Modules/Roles/Controllers/RolesController.cs` | — |
| authUrl | POST | `/api/usuarios/gestion/buscar` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | — |
| authUrl | POST | `/api/usuarios/gestion/cuentas/estado` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | 20.06, 20.07 |
| authUrl | POST | `/api/usuarios/gestion/destinos` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | — |
| authUrl | POST | `/api/usuarios/gestion/destinos/buscar` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | — |
| authUrl | POST | `/api/usuarios/gestion/listar` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | 20.01 |
| authUrl | POST | `/api/usuarios/gestion/membresias/lote` | `OrqelithAuth/Modules/GestionUsuarios/Controllers/GestionUsuariosController.cs` | 20.03, 20.04 |
| authUrl | PUT | `/api/flujos/solicitudes/{id:guid}/decision` | `OrqelithAuth/Modules/Flujos/Controllers/FlujosController.cs` | 08.06, 08.07 |
| clientesUrl | GET | `/api/personas/{id:guid}/cobro` | `OrqelithClientes/Modules/Personas/Controllers/PersonasController.cs` | 11.06a |
| clientesUrl | PATCH | `/api/empresas/{id:guid}` | `OrqelithClientes/Modules/Empresas/Controllers/EmpresasController.cs` | 03.08, 03.08b |
| clientesUrl | PATCH | `/api/personas/{id:guid}` | `OrqelithClientes/Modules/Personas/Controllers/PersonasController.cs` | 03.05, 03.05a, 18.04 |
| clientesUrl | POST | `/api/empresas` | `OrqelithClientes/Modules/Empresas/Controllers/EmpresasController.cs` | 03.02 |
| clientesUrl | POST | `/api/empresas/buscar` | `OrqelithClientes/Modules/Empresas/Controllers/EmpresasController.cs` | 03.08d |
| clientesUrl | POST | `/api/empresas/listar` | `OrqelithClientes/Modules/Empresas/Controllers/EmpresasController.cs` | — |
| clientesUrl | POST | `/api/personas` | `OrqelithClientes/Modules/Personas/Controllers/PersonasController.cs` | 03.01, 03.01a, 12.03 |
| clientesUrl | POST | `/api/personas/buscar` | `OrqelithClientes/Modules/Personas/Controllers/PersonasController.cs` | 03.05c, 11.06, 24.06 |
| clientesUrl | POST | `/api/personas/listar` | `OrqelithClientes/Modules/Personas/Controllers/PersonasController.cs` | 15.08, 23.02, 24.01, 24.04, 24.05 |
| cobrosUrl | GET | `/api/cobros/{cobroId:guid}/conciliacion` | `OrqelithCobros/Modules/Conciliacion/Controllers/ConciliacionController.cs` | 07.03 |
| cobrosUrl | GET | `/api/cobros/{cobroId:guid}/saldo` | `OrqelithCobros/Modules/Pagos/Controllers/PagosController.cs` | 04.06, 04.10 |
| cobrosUrl | PATCH | `/api/cobros/{id:guid}` | `OrqelithCobros/Modules/Cobros/Controllers/CobrosController.cs` | 04.17, 04.17a |
| cobrosUrl | POST | `/api/cobros` | `OrqelithCobros/Modules/Cobros/Controllers/CobrosController.cs` | 04.01, 04.16, 12.05 |
| cobrosUrl | POST | `/api/cobros/buscar` | `OrqelithCobros/Modules/Cobros/Controllers/CobrosController.cs` | 04.17c, 25.03 |
| cobrosUrl | POST | `/api/cobros/listar` | `OrqelithCobros/Modules/Cobros/Controllers/CobrosController.cs` | 23.03, 25.01, 25.02 |
| cobrosUrl | POST | `/api/cobros/{cobroId:guid}/abonos` | `OrqelithCobros/Modules/Pagos/Controllers/PagosController.cs` | 04.04, 04.05, 04.07, 04.08, 18.07 |
| cobrosUrl | POST | `/api/cobros/{cobroId:guid}/movimientos` | `OrqelithCobros/Modules/Pagos/Controllers/PagosController.cs` | 04.12 |
| cobrosUrl | POST | `/api/cobros/{cobroId:guid}/pagos` | `OrqelithCobros/Modules/Pagos/Controllers/PagosController.cs` | 04.09, 04.11 |
| authUrl | GET | `/health` | `OrqelithAuth/Program.cs` | — |
| authUrl | GET | `/health/ready` | `OrqelithAuth/Program.cs` | 00.04 |
| clientesUrl | GET | `/health` | `OrqelithClientes/Program.cs` | — |
| clientesUrl | GET | `/health/ready` | `OrqelithClientes/Program.cs` | 00.05 |
| cobrosUrl | GET | `/health` | `OrqelithCobros/Program.cs` | — |
| cobrosUrl | GET | `/health/ready` | `OrqelithCobros/Program.cs` | 00.06 |

`—` significa sin solicitud dedicada en la colección Postman. El inventario contiene rutas declaradas en controladores y health checks; no acredita que las solicitudes hayan sido ejecutadas.
