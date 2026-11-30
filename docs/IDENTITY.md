# Tramavirel — identity and compatibility

[Español](IDENTITY.es.md) · [Home](../README.md)

TRAMAVIREL (formerly Orqelith) is a modular business management platform under development, with Emerald design. Rebranding does not change behavior or constitute a new functional product. The [approved logo](assets/tramavirel-logo.png) was generated with AI assistance; the [license](../LICENSE) reserves only lawfully held rights. No trademark or copyright registration or graphic exclusivity is claimed. The repository remains private until the owner's express decision.

## Technical compatibility

Keep `Orqelith.sln`, .NET project paths/names, namespaces, assemblies, Angular/npm configuration, Postman identifiers/files, Docker, workflows, variables, API routes, headers, cookies, storage and MFA keys, JWT, existing databases and migrations. Fresh installations configure `TramavirelAuthDb`, `TramavirelClientesDb` and `TramavirelCobrosDb` without renaming existing databases. Do not perform a global Orqelith-to-Tramavirel replacement. The GitHub name and local folders are not renamed by this package. The old SVG remains as a historical asset; branding views use the new local PNG.

## Evidence and scope

- Git baseline `c2a1702`, PR #23, dated 2026-11-29: 329 non-SQL backend tests and 33 SQL tests passed in candidate CI; post-merge checks confirmed by the maintainer; local validation confirmed NuGet restore, Release build and EF CLI 10.0.15.
- Prior E1-R9 evidence: 12/12 blocks, 40/40 Postman requests and 222 Vitest tests; do not attribute these results to the new identity without validation.
- B3: 20/20 files restored with SHA-256 verification; SQL database recovery not tested. Local SDK/runtime, CodeQL/Semgrep and SQL recovery deferred; no global environment changes or changes to other projects. RS256 pending and out of scope.
- Identity integrated in `17d1982` according to maintainer evidence: build, frontend tests and visual review of login, light/dark mode, favicon, menu and other documented flows. No new execution of every suite is claimed. Rebranding changed presentation and documentation, not methods, contracts, dependencies or schema. The subsequent installation candidate awaits acceptance.
- Accounting, human resources, payroll and new modules belong to the [roadmap](ROADMAP.md); they are not represented as implemented.
- The owner reports the DNDA application was submitted and is under review; no granted certificate is claimed. SIC trademark/logo registration is deferred. Do not publish the filing number or personal information.
