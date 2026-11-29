# HTTP routes and Postman coverage

Static inspection of Route/Http attributes and health endpoints in baseline `400adab`. 89/89 routes have an associated request; 197 requests in that historical baseline; 207 in E1-P1. Not functional coverage or execution evidence. SignalR and offline utilities are not REST routes.

| Service | HTTP | Route | Controller / source | Postman |
|---|---|---|---|---|
| authUrl | DELETE | `/api/auth/sessions/{sid:guid}` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 13.07 |
| authUrl | GET | `/api/auth/session/validate` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 01.07, 15.10, 16.02 |
| authUrl | GET | `/api/catalogos/geografia/{pais}` | `OrqelithAuth/Modules/Users/GeographyController.cs` | 21.02 |
| authUrl | GET | `/api/estructura/sucursales/propias` | `OrqelithAuth/Modules/Estructura/SucursalesPropiasController.cs` | 06.06 |
| authUrl | GET | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones` | `OrqelithAuth/Modules/Estructura/AsignacionSucursalController.cs` | 06.04 |
| authUrl | GET | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones/propia` | `OrqelithAuth/Modules/Estructura/AsignacionSucursalController.cs` | 06.07 |
| authUrl | GET | `/api/estructura/unidades` | `OrqelithAuth/Modules/Estructura/EstructuraController.cs` | 06.01 |
| authUrl | GET | `/api/flujos/reglas` | `OrqelithAuth/Modules/Flujos/FlujosController.cs` | 08.01 |
| authUrl | GET | `/api/flujos/responsables` | `OrqelithAuth/Modules/Flujos/FlujosController.cs` | 08.02 |
| authUrl | GET | `/api/flujos/solicitudes` | `OrqelithAuth/Modules/Flujos/FlujosController.cs` | 08.05 |
| authUrl | GET | `/api/modulos/actual` | `OrqelithAuth/Modules/Modulos/ModulosController.cs` | 07.01, 07.06 |
| authUrl | GET | `/api/modulos/admision/{code}` | `OrqelithAuth/Modules/Modulos/ModulosController.cs` | 07.02, 07.05, 07.08 |
| authUrl | GET | `/api/organizaciones/actual` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 15.11 |
| authUrl | GET | `/api/organizaciones/{orgId:guid}` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 15.01, 15.13 |
| authUrl | GET | `/api/personal/cuentas` | `OrqelithAuth/Modules/Personal/CuentasPersonalesController.cs` | 09.02 |
| authUrl | GET | `/api/personal/espacio` | `OrqelithAuth/Modules/Personal/EspacioPersonalController.cs` | 09.07 |
| authUrl | GET | `/api/usuarios/me` | `OrqelithAuth/Modules/Users/UsuariosController.cs` | 01.05, 11.01 |
| authUrl | GET | `/health` | `OrqelithAuth/Program.cs` | 00.01, 18.01 |
| authUrl | GET | `/health/ready` | `OrqelithAuth/Program.cs` | 00.04 |
| authUrl | PATCH | `/api/organizaciones/{orgId:guid}/estado` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 16.01, 16.03 |
| authUrl | POST | `/api/auth/contexto/salir` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 09.01, 15.07, 17.04 |
| authUrl | POST | `/api/auth/contexto/{organizacionId:guid}` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 02.03, 05.10, 05.12, 09.12, 12.02, 15.09, 17.03 |
| authUrl | POST | `/api/auth/email/confirmar` | `OrqelithAuth/Modules/Auth/EmailSecurityController.cs` | 13.04 |
| authUrl | POST | `/api/auth/email/enviar-confirmacion` | `OrqelithAuth/Modules/Auth/EmailSecurityController.cs` | 13.03 |
| authUrl | POST | `/api/auth/email/recuperacion/confirmar` | `OrqelithAuth/Modules/Auth/EmailSecurityController.cs` | 13.06, 18.09 |
| authUrl | POST | `/api/auth/email/recuperacion/solicitar` | `OrqelithAuth/Modules/Auth/EmailSecurityController.cs` | 13.05, 21.03 |
| authUrl | POST | `/api/auth/login` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 01.01, 01.04, 05.02, 05.04, 05.06, 05.09, 05.11, 09.04, 09.06, 17.01 |
| authUrl | POST | `/api/auth/logout` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 13.08, 17.06 |
| authUrl | POST | `/api/auth/logout-all` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 13.09 |
| authUrl | POST | `/api/auth/mfa/disable` | `OrqelithAuth/Modules/Auth/MfaController.cs` | 19.05, 19.06 |
| authUrl | POST | `/api/auth/mfa/enable` | `OrqelithAuth/Modules/Auth/MfaController.cs` | 01.03, 05.08 |
| authUrl | POST | `/api/auth/mfa/setup` | `OrqelithAuth/Modules/Auth/MfaController.cs` | 01.02, 05.07 |
| authUrl | POST | `/api/auth/password/change` | `OrqelithAuth/Modules/Auth/PasswordController.cs` | 05.03, 05.05, 09.05, 21.01 |
| authUrl | POST | `/api/auth/refresh` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 13.02, 17.02, 17.05, 17.07 |
| authUrl | POST | `/api/auth/register` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 15.14 |
| authUrl | POST | `/api/auth/session/activity` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 10.01 |
| authUrl | POST | `/api/auth/sessions` | `OrqelithAuth/Modules/Auth/AuthController.cs` | 01.08, 11.08, 13.01 |
| authUrl | POST | `/api/estructura/unidades` | `OrqelithAuth/Modules/Estructura/EstructuraController.cs` | 06.02 |
| authUrl | POST | `/api/flujos/solicitudes` | `OrqelithAuth/Modules/Flujos/FlujosController.cs` | 08.04 |
| authUrl | POST | `/api/organizaciones` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 02.01, 11.03, 11.07, 12.01, 19.01, 19.02, 19.03, 19.04 |
| authUrl | POST | `/api/organizaciones/auditoria/listar` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 20.08 |
| authUrl | POST | `/api/organizaciones/estado/impacto` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 22.01, 22.03 |
| authUrl | POST | `/api/organizaciones/estado/lote` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 22.02, 22.04 |
| authUrl | POST | `/api/organizaciones/listar` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 02.02, 23.05 |
| authUrl | POST | `/api/organizaciones/mias` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 02.04, 05.13 |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/auditoria` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 02.05, 15.06, 18.08, 20.10 |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 05.01 |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios/listar` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 15.03 |
| authUrl | POST | `/api/organizaciones/{orgId:guid}/usuarios/{usuarioId:guid}/invitacion` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 15.05 |
| authUrl | POST | `/api/personal/cuentas` | `OrqelithAuth/Modules/Personal/CuentasPersonalesController.cs` | 09.03 |
| authUrl | POST | `/api/personal/espacio` | `OrqelithAuth/Modules/Personal/EspacioPersonalController.cs` | 09.08 |
| authUrl | POST | `/api/roles` | `OrqelithAuth/Modules/Roles/RolesController.cs` | 01.06, 11.02, 23.01, 23.04 |
| authUrl | POST | `/api/usuarios/gestion/cuentas/estado` | `OrqelithAuth/Modules/Users/GestionUsuariosController.cs` | 20.06, 20.07 |
| authUrl | POST | `/api/usuarios/gestion/destinos` | `OrqelithAuth/Modules/Users/GestionUsuariosController.cs` | 20.02 |
| authUrl | POST | `/api/usuarios/gestion/listar` | `OrqelithAuth/Modules/Users/GestionUsuariosController.cs` | 20.01 |
| authUrl | POST | `/api/usuarios/gestion/membresias/lote` | `OrqelithAuth/Modules/Users/GestionUsuariosController.cs` | 20.03, 20.04 |
| authUrl | PUT | `/api/estructura/sucursales/{sucursalId:guid}/asignaciones/{usuarioId:guid}` | `OrqelithAuth/Modules/Estructura/AsignacionSucursalController.cs` | 06.05 |
| authUrl | PUT | `/api/estructura/unidades/{id:guid}` | `OrqelithAuth/Modules/Estructura/EstructuraController.cs` | 06.03 |
| authUrl | PUT | `/api/flujos/reglas` | `OrqelithAuth/Modules/Flujos/FlujosController.cs` | 08.03 |
| authUrl | PUT | `/api/flujos/solicitudes/{id:guid}/decision` | `OrqelithAuth/Modules/Flujos/FlujosController.cs` | 08.06, 08.07 |
| authUrl | PUT | `/api/modulos/{code}/admision` | `OrqelithAuth/Modules/Modulos/ModulosController.cs` | 07.04, 07.07 |
| authUrl | PUT | `/api/organizaciones/{orgId:guid}` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 15.02, 15.12, 16.04 |
| authUrl | PUT | `/api/organizaciones/{orgId:guid}/miembros` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 11.04 |
| authUrl | PUT | `/api/organizaciones/{orgId:guid}/usuarios/{usuarioId:guid}` | `OrqelithAuth/Modules/Organizaciones/OrganizacionesController.cs` | 15.04 |
| authUrl | PUT | `/api/personal/cuentas/{id:guid}/estado` | `OrqelithAuth/Modules/Personal/CuentasPersonalesController.cs` | 09.10, 09.11 |
| authUrl | PUT | `/api/personal/espacio` | `OrqelithAuth/Modules/Personal/EspacioPersonalController.cs` | 09.09 |
| authUrl | PUT | `/api/usuarios/gestion/{org:guid}/{id:guid}` | `OrqelithAuth/Modules/Users/GestionUsuariosController.cs` | 20.05 |
| authUrl | PUT | `/api/usuarios/gestion/{org:guid}/{id:guid}/membresia` | `OrqelithAuth/Modules/Users/GestionUsuariosController.cs` | 20.09 |
| clientesUrl | GET | `/api/empresas/{id:guid}` | `OrqelithClientes/Modules/Empresas/EmpresasController.cs` | 03.07, 03.08d, 18.05 |
| clientesUrl | GET | `/api/personas/{id:guid}` | `OrqelithClientes/Modules/Personas/PersonasController.cs` | 03.04, 03.05c, 11.06, 12.06, 12.07, 12.08, 24.03, 24.06, 24.07 |
| clientesUrl | GET | `/health` | `OrqelithClientes/Program.cs` | 00.02, 18.02 |
| clientesUrl | GET | `/health/ready` | `OrqelithClientes/Program.cs` | 00.05 |
| clientesUrl | POST | `/api/empresas` | `OrqelithClientes/Modules/Empresas/EmpresasController.cs` | 03.02, 11.05, 12.04 |
| clientesUrl | POST | `/api/empresas/listar` | `OrqelithClientes/Modules/Empresas/EmpresasController.cs` | 03.06, 14.03 |
| clientesUrl | POST | `/api/personas` | `OrqelithClientes/Modules/Personas/PersonasController.cs` | 03.01, 12.03 |
| clientesUrl | POST | `/api/personas/listar` | `OrqelithClientes/Modules/Personas/PersonasController.cs` | 03.03, 14.01, 14.02, 14.05, 15.08, 23.02, 24.01, 24.02, 24.04, 24.05, 25.05 |
| clientesUrl | PUT | `/api/empresas/{id:guid}` | `OrqelithClientes/Modules/Empresas/EmpresasController.cs` | 03.08, 03.08a, 03.08b, 03.08c |
| clientesUrl | PUT | `/api/personas/{id:guid}` | `OrqelithClientes/Modules/Personas/PersonasController.cs` | 03.05, 03.05a, 03.05b, 18.04 |
| cobrosUrl | GET | `/api/cobros/{cobroId:guid}/conciliacion` | `OrqelithCobros/Modules/Conciliacion/ConciliacionController.cs` | 07.03 |
| cobrosUrl | GET | `/api/cobros/{cobroId:guid}/saldo` | `OrqelithCobros/Modules/Pagos/PagosController.cs` | 04.03, 04.06, 04.10 |
| cobrosUrl | GET | `/api/cobros/{id:guid}` | `OrqelithCobros/Modules/Cobros/CobrosController.cs` | 04.02, 04.14, 04.17c, 04.18, 18.06, 25.03 |
| cobrosUrl | GET | `/health` | `OrqelithCobros/Program.cs` | 00.03, 18.03 |
| cobrosUrl | GET | `/health/ready` | `OrqelithCobros/Program.cs` | 00.06 |
| cobrosUrl | POST | `/api/cobros` | `OrqelithCobros/Modules/Cobros/CobrosController.cs` | 04.01, 04.16, 12.05 |
| cobrosUrl | POST | `/api/cobros/listar` | `OrqelithCobros/Modules/Cobros/CobrosController.cs` | 04.15, 14.04, 23.03, 25.01, 25.02, 25.04 |
| cobrosUrl | POST | `/api/cobros/{cobroId:guid}/abonos` | `OrqelithCobros/Modules/Pagos/PagosController.cs` | 04.04, 04.05, 04.07, 04.08, 04.13, 18.07 |
| cobrosUrl | POST | `/api/cobros/{cobroId:guid}/movimientos` | `OrqelithCobros/Modules/Pagos/PagosController.cs` | 04.12 |
| cobrosUrl | POST | `/api/cobros/{cobroId:guid}/pagos` | `OrqelithCobros/Modules/Pagos/PagosController.cs` | 04.09, 04.11 |
| cobrosUrl | PUT | `/api/cobros/{id:guid}` | `OrqelithCobros/Modules/Cobros/CobrosController.cs` | 04.17, 04.17a, 04.17b |
