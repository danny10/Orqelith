> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Guía completa de Postman — 115 solicitudes

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](POSTMAN.md) · [Índice](INDEX.es.md)

Archivos incluidos: `postman/Orqelith.postman_collection.json` y `postman/Orqelith.postman_environment.example.json` (entorno **sin valores secretos**). No se requiere crear peticiones desde cero. **No publiques nunca el entorno después de usarlo**, porque guarda JWT y refresh tokens durante las pruebas.

**Listados filtrables:** las solicitudes de listado existentes se convirtieron de GET a POST con JSON (sin duplicar métodos). La colección se amplió de 76 a 99 solicitudes por la carpeta de paginación/disponibilidad. Vuelve a importar la colección **sin reemplazar tu entorno privado**; encontrarás ejemplos de filtros y ordenamiento en [Paginación y SignalR](PAGINACION_Y_REALTIME.es.md).

## 1. Importar y conectar

1. Inicia las APIs (`:5101`, `:5102`, `:5103`) y verifica `/health`.
2. En Postman pulsa **Import** e importa los dos JSON.
3. Selecciona el entorno importado (puedes renombrarlo localmente).
4. En ese entorno coloca `adminEmail` y `adminPassword` del Global que creaste **tú** con el script local. No son datos públicos. Los códigos MFA se actualizan al iniciar sesión; `adminCodigoMfa` es un código de seis dígitos **temporal**, no el secreto TOTP.
5. Si cambiaste los puertos, ajusta las variables de **colección** `authUrl`, `clientesUrl`, `cobrosUrl`.

## 2. Orden recomendado

| Carpeta | Solicitudes | Qué se comprueba / instrucción |
|---|---:|---|
| **00 — Health** | 3 | `200` en Auth, Clientes y Cobros. |
| **01 — Administrador Global** | 5 | Login, perfil, roles, sesión; guarda `globalAccessToken` y otros valores. |
| **02 — MFA** | 2 | **Solo una vez por Global nuevo**. Setup entrega su `secret`; registra cuenta en Authenticator y habilítala con TOTP. Omite si MFA ya activa. |
| **03 — Organización** | 5 | Crear tenant A, listar, seleccionar contexto y auditar. `accessToken` debe pertenecer al contexto correcto. |
| **04 — Clientes** | 8 | Crear y gestionar persona/empresa cliente dentro del tenant. |
| **05 — Cobros y pagos** | 18 | 500.000 COP → abono 200.000 → saldo 300.000 → pago 300.000 → saldo 0; también rechazos `409` e idempotencia. |
| **06 — Onboarding** | 12 | Cuentas Admin Empresa y Operador. Confirma correos **antes de asignar membresías**. Admin Empresa configura MFA propio. |
| **07 — Seguridad negativa** | 8 | `401` sin JWT, `403` para acciones no permitidas, `200` para lectura permitida. |
| **08 — Aislamiento tenant A/B** | 6 | Global crea tenant B/persona B; Operador A y Admin A reciben `404`; Global en contexto B recibe `200`. |
| **09 — Cuenta y sesiones** | 9 | Refresh, correo, recuperación, revocación/logout. **Manual y disruptiva**. No ejecutarla en bloque. |
| **10 — Paginación y disponibilidad** | 8 | Listados POST con JSON, límites y `/health/ready`. |

**No uses Collection Runner indiscriminadamente**: hay altas, MFA, rotación y revocación de sesiones. Las pruebas negativas `401`, `403`, `404` y `409` pueden ser respuestas **correctas**; verifica también **Test Results**.

## 3. Variables importantes

| Variable | Origen |
|---|---|
| `globalAccessToken` | Login Global (01-01) |
| `organizacionId` | Crear organización (03-01) |
| `accessToken` | Cambiar contexto a organización (03-03) |
| `personaId`, `empresaId` | Crear clientes (04) |
| `cobroId` y claves idempotentes | Flujo financiero (05) |
| `adminEmpresaToken`, `operadorToken` | Login y contexto (06) |
| `organizacionBId`, `orgBToken`, `personaBId` | Escenario de aislamiento (08) |
| `emailConfirmUserId`, `emailConfirmToken` | Correo recibido mediante Mailpit/SMTP (09-04) |
| `recoveryUserId`, `recoveryToken`, `recoveryNewPassword` | Correo de recuperación y contraseña nueva solo de prueba (09-06) |
| `sesionId` | Consultar sesiones 09-01; elegir una sesión propia existente (09-07) |

## 4. MFA, errores HTTP y vigencias

- Cada usuario tiene **su propia** clave TOTP; no uses el autenticador del Global para Admin Empresa.
- Un `401` al consultar roles con `operadorToken` puede significar sesión vencida: renueva `06-10` y `06-11` y reintenta la solicitud. El resultado **esperado para una prohibición de permisos es 403**.
- MFA se valida durante el login y conserva la prueba durante la sesión válida (máximo 8 h).
- `403` al intentar ver datos de tenant B desde A no demuestra por sí solo aislamiento de registro si la política de MFA interviene; la prueba 08-05 espera **404** con Admin Empresa autenticado y MFA vigente.

## 5. Métodos de correo que aún faltan validar

- **09-04** requiere `UsuarioId` (GUID) y token de **confirmación enviado por correo**. No se almacena como texto recuperable en SQL Server.
- **09-06** requiere `UsuarioId` y token de **reset enviado por correo**, además de contraseña nueva. Puede revocar sesiones; utiliza un usuario demo.
- El proveedor de correo local **Mailpit no está instalado** todavía. La integración está preparada, pero esas dos respuestas **no se deben marcar como aprobadas**. [Guía de correo](MAIL.es.md).

## 6. En un clon recién creado

El revisor debe crear primero su Global y organización; las carpetas 06 y 08 dependen de datos generados por solicitudes anteriores. Las cuentas, claves JWT y tokens **no** están pregrabados en Git. Si no necesita comprobar seguridad multiempresa desde cero, puede detenerse tras el flujo 00–05.


## Transporte seguro de sesión y validación
Consulta [seguridad y criterios de aceptación](HARDENING.es.md). El refresh JSON solo está disponible para clientes de desarrollo sin contexto de navegador; Angular usa cookie HttpOnly.
