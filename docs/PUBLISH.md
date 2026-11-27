# Safe GitHub publication

[Español](PUBLISH.es.md) · [Index](INDEX.md)

Phase 3 has not been published. The last confirmed GitHub base in continuity was `8ceffb2` (PR #2); check the actual remote before proceeding. Do not run `git init`, force push or recreate the existing repository.

1. Audit dependencies, secrets, licenses, production configuration and CI for the local version. Never publish data, passwords, JWTs, MFA keys, private connections, used Postman exports, logs, backups, `.env`, bin/obj or npm dependencies.
2. Back up original project code, databases and configuration outside the repository. Review pending migrations and SQL target; never copy validation data/secrets into the original. Transfer only authorized files, check hashes and perform targeted regression.
3. Obtain a clean clone of the existing repository and verify `git status` and remote. Branch from the current base and transfer only reviewed public source/documents. Separate formatting from functional changes when possible without restoring old code.
4. Review `git diff`, `git diff --cached`, `git ls-files` and history; run `scripts/COMPROBAR_PUBLICACION.ps1` if present. Its output is not a substitute for human review or secret scanning. If a secret was exposed, revoke/rotate it and address history separately.
5. Integrate format gates into CI and verify hooks without relying on them as security. PR, review and hosted CI for the exact revision; no merge before authorization. Branch protection and dependency audit remain to be confirmed.
6. Record commit, PR, CI results, migrations and final version. Do not publish an old snapshot or claim deployment. Production requirements and real email remain separate.

[Testing](TESTING.md) · [Security](SECURITY.md).


## Current references

[Setup](SETUP.md) · [Project structure](PROJECT-STRUCTURE.md) · [Postman](POSTMAN.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

Real mail delivery pending; SMTP is not required. The setup and administrative activation guide supersede older instructions. PR #10 merged; new Postman review pending execution.
