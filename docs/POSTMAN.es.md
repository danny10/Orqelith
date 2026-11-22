# Postman — guía de uso y pruebas

[English](POSTMAN.md) · [Instalación](SETUP.es.md)

## Qué importar

1. `postman/Orqelith.postman_collection.json`: **84 peticiones REST** organizadas en las carpetas 00–10; preserva scripts que capturan IDs y tokens durante la ejecución.
2. `postman/Orqelith.postman_environment.example.json`: **plantilla sin credenciales**; duplica el entorno en Postman y añade los valores reales solo en tu equipo. Selecciónalo como entorno activo.
3. `postman/Orqelith_Regresion_POST_Seguridad.postman_collection.json`: **17 escenarios de regresión**, separados de la colección principal. No son 17 endpoints adicionales.

**Nunca subas a GitHub tu exportación privada de Postman ni tokens accesibles por terceros.** No pegues literales `{{adminEmpresaToken}}` en el HTML; pega el valor JWT real de la variable.

## Orden recomendado (público revisor)

| Carpeta | Acciones y dependencias |
| --- | --- |
| `00` | Health/Auth, Clientes y Cobros (`GET /health`) |
| `01` | Login Global, mi usuario, roles, validar sesión, listar sesiones |
| `02` | MFA setup/enable **solo la primera vez**; usa TOTP válido de la cuenta |
| `03` | Crear organización A, listar, cambiar contexto, membresías, auditoría |
| `04` | Crear persona y empresa cliente, consultar, editar, listar POST+JSON |
| `05` | Cobro 500.000 COP → abono 200.000 → saldo 300.000 → pago 300.000 → saldo cero; reintentos idempotentes y sobrepago 409; cobro empresarial para SignalR |
| `06` | Registrar Admin Empresa y Operador, asignar membresías, login/MFA/contexto para ambos |
| `07` | Negativas 401/403 y roles no autorizados |
| `08` | Crear organización B y probar visibilidad aislada (ID B no debe filtrarse a A) |
| `09` | Sesiones, refresh, revocación, logout y flujos de correo; **09-04 y 09-06** necesitan tokens de correo aún no verificados |
| `10` | Listados paginados POST+JSON, tamaño máximo 100, readiness SQL/dependencias |

En un clon limpio, crea primero la cuenta Global mediante `CREAR_ADMIN_GLOBAL_LOCAL.ps1`. Las carpetas 06, 08 y 09 dependen de usuarios y registros creados previamente; **no ejecutes la colección completa sin revisar solicitudes que crean, modifican o revocan datos**.

## Variables clave

| Variable | Valor necesario |
| --- | --- |
| `authUrl`, `clientesUrl`, `cobrosUrl` | `http://localhost:5101`, `:5102`, `:5103` |
| `adminEmail`, `adminPassword` | Cuenta Global generada en bootstrap (privado) |
| `globalAccessToken` | JWT de login Global |
| `adminCodigoMfa` | Código TOTP actual del Global al cambiar a B |
| `organizacionId`, `organizacionBId` | ID retornados por creación de organizaciones, **no hardcodeados** |
| `adminEmpresaToken` | JWT con **contexto A** generado en `06 → 09` |
| `operadorToken` | JWT con **contexto A** generado en `06 → 11` |
| `orgBToken` | JWT de contexto B generado en `08 → 02` |
| `personaId`, `empresaId`, `cobroId`, `cobroEmpresaId` | IDs guardados por solicitudes anteriores |
| `sesionId` | Sesión del operador comprobada mediante `GetMySessionId()` en el HTML |

## Ejemplo concreto de listado POST

```http
POST http://localhost:5102/api/personas/listar
Authorization: Bearer <JWT_CON_CONTEXTO_DE_ORGANIZACION>
Content-Type: application/json
```

```json
{"pagina":1,"tamanoPagina":20}
```

Para listar cobros: `POST /api/cobros/listar` con `{"pagina":1,"tamanoPagina":20,"personaId":"<GUID_DE_CLIENTE>"}`. Los parámetros de búsqueda/orden válidos dependen de los DTO de cada servicio. Los IDs puntuales siguen usando `GET /recurso/{id}`.

## Prueba de aislamiento A/B y sesión revocada

1. Prepara los contextos de Admin A, Operador A y usuario Global en contexto B, cada uno con su token.
2. Conecta los tres en `tools/Orqelith_SignalR_Prueba_Visual.html` y selecciona Cobros (5103).
3. Ejecuta `05 → 16` para **crear** un cobro empresarial; Admin A y Operador A deben recibir `cobro.changed`; B no.
4. En Operador pulsa **Consultar sesión** y copia el `sesionId` mostrado por esa conexión WebSocket (no infieras por fecha).
5. Ejecuta `09 → 07 · Revocar una sesión propia` con **`{{operadorToken}}`** y ese `sesionId`: respuesta `204`.
6. Sin reconectar Operador, verifica cierre automático del WebSocket. Luego ejecuta `05 → 17` con **`{{adminEmpresaToken}}`**; Admin A recibe `updated`, Operador revocado no y B no. [Guía con diagnóstico](SIGNALR.es.md).

## Regresiones de seguridad

La colección separada tiene 17 casos: `401` sin JWT/token mal formado; `403` por permisos; `200` con listados filtrados según organización; `404` al pedir un ID externo; `400` para tamaño 101 y orden no permitido. **Los códigos esperados son objetivos de prueba, no resultados acreditados de esta exportación.**

## Correo y MFA

MFA utiliza la app autenticadora TOTP vinculada al usuario; no se genera un código administrativo desde Postman. Los métodos **09-04** y **09-06** requieren el token recibido vía correo y siguen pendientes de la configuración/verificación de entrega SMTP/Mailpit. Usa cuentas de demo, nunca reales.
