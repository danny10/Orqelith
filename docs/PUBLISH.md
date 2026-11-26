# Safe GitHub publishing guide

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](PUBLISH.es.md) · [Index](INDEX.md)

## Most important: publish your actual latest local source

This kit includes a **reference snapshot reconstructed from files available when the package was prepared**. The user's subsequent edits under `%USERPROFILE%\Desktop\Orqelith` are **not accessible to this environment**. Before publishing, run the kit-root `PREPARAR_PUBLICACION_DESDE_LOCAL.ps1` script. It copies the real local code **without modifying the original**, adds bilingual docs and Postman examples, excludes private files and produces a review folder. Do not publish an older reference archive if the current local project has changed.

```powershell
# Run in the downloaded kit directory, not the source project:
powershell -ExecutionPolicy Bypass -File .\PREPARAR_PUBLICACION_DESDE_LOCAL.ps1
```

It does **not** push to GitHub. Inspect the output and confirm `Orqelith.sln`, service code, migrations, the session MFA and lifetime changes and both mail modes came from your latest local copy.

## Mandatory review before pushing

1. Review `git status`, `git diff --cached --name-only`, `git diff --cached`, and `git ls-files`.
2. Run `powershell -ExecutionPolicy Bypass -File .\scripts\COMPROBAR_PUBLICACION.ps1` in the exported folder. A pass is **not** a security audit.
3. Exclude `appsettings.Development.json`, `.env`, JWT/SQL/SMTP keys, TOTP tokens, **used** Postman environments, backups, `.bak` databases, logs, old `.git` history and personal data.
4. Verify ownership and licensing of each source file; do not publish employer/client code or private designs.
5. Audit Git history as well as working files: removing a key from a new commit does **not** erase earlier commits. Build a clean repo and rotate compromised secrets if needed.
6. Include only safe `appsettings.json` (blank secrets), EF migrations, README ES/EN, safe Postman *example*, docs and `.gitignore`.

## Manual publication (after review)

```powershell
git init
git add .
git diff --cached --name-only
# Carefully inspect staged files.
git commit -m "docs: publish Orqelith multi-tenant backend portfolio"
git branch -M main
git remote add origin https://github.com/YOUR_USERNAME/YOUR_REPOSITORY.git
git push -u origin main
```

The repository must belong to the candidate. No GitHub username or URL is invented. A private repo can be used during review; confirm the visibility required for the application before submission.

## How to describe the project

“Independent work in progress built with .NET 10, SQL Server, Identity/JWT and multi-tenant security. Includes customers, transactional charges/payments and idempotency, bilingual documentation and Postman tests. Inventory, sales, invoicing and frontend are on the roadmap. SMTP adapter is implemented, but delivery is not yet verified.”
