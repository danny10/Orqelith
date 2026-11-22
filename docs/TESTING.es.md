# Pruebas y calidad

[English](TESTING.md)

## Qué contiene el repositorio

- Proyectos xUnit en `tests/OrqelithAuth.Tests`, `OrqelithClientes.Tests` y `OrqelithCobros.Tests`.
- Colección Postman **84 solicitudes** y regresión POST con **17 escenarios** independientes.
- Prueba manual WebSocket de SignalR por organización y desconexión de sesión revocada, con HTML incluido.
- GitHub Actions `.github/workflows/ci.yml` con restore, build, tests no-SQL y consulta de vulnerabilidades NuGet.

## Comandos

```powershell
dotnet restore Orqelith.sln
dotnet build Orqelith.sln -c Release
dotnet test Orqelith.sln -c Release --filter "Category!=SqlServer"
dotnet list Orqelith.sln package --vulnerable --include-transitive
```

Las pruebas de SQL se ejecutan **aisladamente**, usando scripts bajo `scripts/` y bases controladas (no apuntar a datos reales). **Antecedentes informados por el autor:** 74 pruebas sin SQL y 8 de integración SQL aprobadas en ejecuciones previas. No se afirma haberlas vuelto a ejecutar en esta exportación ni se presenta el número como conteo universal del código actual.

## Criterios previos a publicar

- Confirma instalación sobre clon nuevo.
- Ejecuta regresión POST 401/403/404 y A/B en el entorno de prueba.
- Verifica compatibilidad NuGet y ausencia de secretos.
- Prueba el HTML de SignalR desde la carpeta publicada.
- Las funcionalidades de Mailpit/SMTP requieren verificación adicional de email real.
