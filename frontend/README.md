# Tramavirel Admin — Angular / Emerald

[Estado y aceptación ES](../docs/ACCEPTANCE-2026-11-25.es.md) · [Acceptance EN](../docs/ACCEPTANCE-2026-11-25.md)

## Español

Frontend Angular 22.3 + Angular Material, integrado con las APIs .NET 10 reales. Fase administrativa: login/MFA, recuperación de sesión, organizaciones, usuarios, permisos, membresías, perfil, auditoría y sesiones. Las pantallas comerciales completas siguen en el roadmap. Registro público denegado; usar alta administrativa autorizada. MFA al login cuando aplica, no al cambiar de organización durante la sesión válida. JWT 15 min, inactividad 30 min, máximo 8 h. Access JWT en memoria, refresh HttpOnly/SameSite Strict (Secure bajo HTTPS productivo), almacenamiento web solo para identificadores/manejadores no secretos. F5 restaura mediante refresh; no registrar ni compartir tokens. Correo real pendiente de configuración/verificación.

## English

Angular 22.3 + Angular Material administration UI, integrated with real .NET 10 APIs. Administration phase includes login/MFA, session restoration, organizations, users, permissions, memberships, profile, audit and sessions. Full commercial screens remain planned. Public registration is denied; use authorized administrative provisioning. MFA at login when applicable, not during tenant switching in a valid session. JWT 15 min, idle 30 min, absolute 8 h. Access JWT in memory, HttpOnly/SameSite Strict refresh (Secure over production HTTPS), web storage only for non-secret identifiers/handles. Reload restores through refresh; never log or share tokens. Real email delivery requires configuration and verification.

## Inicio local / Local start

Node >=24.15.0 per `package.json`; use a compatible version. From this directory (fresh checkout only, after reviewing lockfile):

```powershell
npm.cmd ci
npm.cmd start
```

Open http://localhost:4200 with local Auth 5101, Clientes 5102 and Cobros 5103 running. Proxy paths: `/auth-api`, `/clientes-api`, `/cobros-api`. Use the same-origin reverse proxy in production and validate HTTPS/CSP/cookies; do not expose database or signing secrets.

## Calidad / Quality

```powershell
npm.cmd run lint
npm.cmd run build
npm.cmd test
npm.cmd audit
```

2026-11-25: 16/16 Vitest files, 52/52 tests, lint/build passed, prior npm audit found zero vulnerabilities (before refresh fix). Results are local developer evidence, not hosted CI or production certification. Optional formatting and license checks: `npm.cmd run format:check`, `npm.cmd run licenses`. Generate API clients only from real Swagger contracts with the existing tooling when needed; do not invent API contracts.

[Recuperación de sesión / Refresh delivery recovery (ES/EN)](docs/REFRESH_RELOAD.md).
