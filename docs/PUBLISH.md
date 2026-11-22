# GitHub preparation and publishing

[Español](PUBLISH.es.md)

**Work on a cleaned COPY, never on the active Windows project directory.** Development copies can contain credentials or sensitive connections, and an existing Git history may preserve previously committed secrets.

## Pre-push checklist

- [ ] Ensure source matches the **latest working local code**, including SignalR revocation and the HTML tester.
- [ ] Verify legal authorship and permission to publish every file; remove third-party proprietary code or secrets.
- [ ] Exclude private `appsettings.Development.json`, `.env`, credentials/JWTs, logs, `.vs`, `bin`, `obj`, SQL backups, filled Postman environments and private datasets.
- [ ] Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\COMPROBAR_PUBLICACION.ps1` plus **manual** review of staged files.
- [ ] Set up a **fresh clone** (SQL, migrations, bootstrap, APIs, Postman) and check test/401/403/A-B/SignalR scenarios.
- [ ] Check direct and transitive NuGet advisories: `dotnet list Orqelith.sln package --vulnerable --include-transitive`.
- [ ] Confirm documentation matches shipped code and sample environment is truly secret-free.

Once the content is verified, initialize a **new** Git repository if necessary, stage and inspect with `git status --short` and `git diff --cached`, commit, add your own empty GitHub remote and push. An automated scan cannot guarantee the absence of credentials. A public repository is **not** a production security assessment.
