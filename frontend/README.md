# Tramavirel Admin — Angular / Emerald

[Frontend ES](../docs/FRONTEND.es.md) · [Frontend EN](../docs/FRONTEND.md) · [Instalación / Setup](../docs/SETUP.es.md)

## Español

Frontend Angular 22.3 + Angular Material, integrado con las APIs .NET 10 reales. Módulos administrativos: login/MFA, recuperación de sesión, organizaciones, usuarios, roles, permisos, membresías, estructura empresarial, asignaciones, cuentas y espacio personal, catálogo de módulos, reglas y solicitudes de aprobación, perfil, auditoría y sesiones. El Administrador Global debe completar MFA antes de acceder a la administración. Las pantallas comerciales completas siguen en el roadmap. Registro público denegado; usar alta administrativa autorizada. MFA al login cuando aplica, no al cambiar de organización durante la sesión válida. JWT 15 min, inactividad 30 min, máximo 8 h. Access JWT en memoria, refresh HttpOnly/SameSite Strict (Secure bajo HTTPS productivo), almacenamiento web solo para identificadores/manejadores no secretos. F5 restaura mediante refresh; no registrar ni compartir tokens. Correo real pendiente de configuración/verificación.

## English

Angular 22.3 + Angular Material administration UI, integrated with real .NET 10 APIs. Administrative modules include login/MFA, session restoration, organizations, users, roles, permissions, memberships, enterprise structure, assignments, personal accounts and space, module catalog, approval rules and requests, profile, audit and sessions. The Global Administrator must complete MFA before accessing administration. Full commercial screens remain planned. Public registration is denied; use authorized administrative provisioning. MFA at login when applicable, not during tenant switching in a valid session. JWT 15 min, idle 30 min, absolute 8 h. Access JWT in memory, HttpOnly/SameSite Strict refresh (Secure over production HTTPS), web storage only for non-secret identifiers/handles. Reload restores through refresh; never log or share tokens. Real email delivery requires configuration and verification.

## Inicio local / Local start

Node.js 26.13.1 es la versión de referencia de la instalación; `package.json` requiere >=24.15.0. / Node.js 26.13.1 is the reference setup version; `package.json` requires >=24.15.0.

Desde esta carpeta, para una instalación limpia / From this directory, for a fresh installation:

```powershell
npm.cmd ci
npm.cmd start
```

Open http://localhost:4200 with local Auth 5101, Clientes 5102 and Cobros 5103 running. Proxy paths: `/auth-api`, `/clientes-api`, `/cobros-api`. Use the same-origin reverse proxy in production and validate HTTPS/CSP/cookies; do not expose database or signing secrets.

## Calidad / Quality

```powershell
npm.cmd run format:check
npm.cmd run lint
npm.cmd run build
npm.cmd test
npm.cmd audit
```

Pruebas automatizadas con Vitest, verificación de formato, lint, build y auditoría de dependencias. / Automated Vitest tests, format checks, lint, build and dependency audits.

Comprobación de licencias / License check: `npm.cmd run licenses`. Consulta / See [Pruebas ES](../docs/TESTING.es.md) · [Testing EN](../docs/TESTING.md). Genera clientes API únicamente a partir de contratos Swagger reales con las herramientas existentes cuando sea necesario. / Generate API clients only from actual Swagger contracts using existing tooling when needed.

[technical reference](../docs/SECURITY-HARDENING.md).
