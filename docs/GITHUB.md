# GitHub publication checklist

[Español](GITHUB.es.md) · [Documentation](README.md)

Tramavirel can be shared as a **source-code repository** even when all three SQL Server databases exist only on the developer's local computer. GitHub does not need to access those databases: CI builds the solution and runs non-SQL xUnit tests.

## Publishable contents

- `Orqelith.sln`, source projects, C# files, existing migrations, tests, safe helper scripts, Postman and bilingual documentation.
- `.github/workflows/ci.yml` restores, builds Release and executes `test --filter 'Category!=SqlServer'`.
- `docker-compose.yml` is **optional for local development** and provisions a separate SQL Server container with its own data volume.

## Before publishing

1. Extract this publication package into **a new folder**; do not overwrite the original local development project.
2. Review `.gitignore`, `appsettings.json`, example configurations, and keep `.env`, private `appsettings.Development.json`, backups, tokens and local secrets out of the repository.
3. From the root, run `dotnet test Orqelith.sln --filter "Category!=SqlServer"` on PowerShell 7 (or `dotnet test Orqelith.sln --filter "Category!=SqlServer"` inside PowerShell). .NET 10 is required. This executes restore, Release build and **non-SQL tests only**.
4. Inspect every file being added to Git. After Git initialization, execute `./scripts/VERIFICAR_ANTES_GITHUB.ps1` and inspect its local report. It never pushes content.
5. Confirm ownership/publication rights for every included file and exclude third-party private data or code.
6. Decide on a license. Without an explicit license, visitors do not automatically receive a right to reuse or redistribute the source.

## Initial push (manual, requires an owned GitHub repository)

Create an **empty** GitHub repository without an automatically generated README, then run:

```powershell
git init
git branch -M main
git add .
git diff --cached --name-only
git diff --cached --check
git status
```

**Review the staged file list before committing.** Your initial push exposes all history pushed to the remote.

```powershell
git commit -m "Initial public Orqelith backend"
git remote add origin https://github.com/USER/REPOSITORY.git
git push -u origin main
```

Replace `USER/REPOSITORY` with the real repo created in the owner's GitHub account. Use official GitHub authentication, not credentials pasted into chat. This ZIP **does not automatically push** anything.

## After publishing

Visit the **Actions** tab on GitHub and review the workflow status. Successful YAML parsing is not proof of a successful CI run. Uploading source code does not host your API or databases; Swagger and Postman continue using localhost until an API is explicitly deployed elsewhere.


## Current references

[Setup](SETUP.md) · [Project structure](PROJECT-STRUCTURE.md) · [Postman](POSTMAN.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

Real mail delivery pending; SMTP is not required. The setup and administrative activation guide supersede older instructions. PR #10 merged; new Postman review pending execution.
