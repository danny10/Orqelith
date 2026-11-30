# Version management and publication

[Español](PUBLISH.es.md) · [Index](INDEX.md)

Repository maintenance reference. To install the application, see the [Windows guide](SETUP.md).

## Change workflow

1. Prepare a branch from the current version and make scoped changes.
2. Review the diff, dependencies, licenses, configuration and applicable migrations.
3. Run relevant tests and continuous integration checks.
4. Open a pull request with scope and validation evidence. Integrate after review and approval.
5. Identify the version by commit and preserve evidence in the change history.

## Publication security

Keep secrets, MFA keys, tokens, private connections, environment files, data, logs and backups outside the repository. Review files and history with secret and dependency checks. Revoke and rotate exposed credentials. Maintain protected backups and check schema compatibility before upgrading installations.

[Testing](TESTING.md) · [Security](SECURITY.md) · [Backup and recovery](BACKUP-RECOVERY.md)
