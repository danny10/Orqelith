#Requires -Version 5.1
# Fresh installation only: local SQL Server, Windows authentication, no global settings.
[CmdletBinding()]
param([string]$SqlServer = 'localhost\SQLEXPRESS', [switch]$AllowExisting)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
if ($AllowExisting) { throw 'Fresh installation only. For existing databases follow docs/BACKUP-RECOVERY.es.md.' }
if (-not (Test-Path -LiteralPath (Join-Path $root 'Orqelith.sln') -PathType Leaf)) { throw 'Project root not found.' }
Assert-TramavirelEnvironment $root
$services = @(Get-TramavirelServices)
$localFile = Join-Path $root 'secrets.tramavirel.json'
if (Test-Path -LiteralPath $localFile) { throw 'Private local configuration already exists. No files were overwritten.' }
foreach ($service in $services) {
    $destination = Join-Path $root "$($service.Project)\appsettings.Development.json"
    if (Test-Path -LiteralPath $destination) { throw "Private configuration already exists for $($service.Project). No files were overwritten." }
    if (-not (Test-Path -LiteralPath (Join-Path $root "$($service.Project)\appsettings.Development.example.json") -PathType Leaf) -or
        -not (Test-Path -LiteralPath (Join-Path $root "$($service.Project)\Migrations") -PathType Container)) { throw "Missing template or migrations for $($service.Project)." }
}
function Assert-FreshSqlInstance {
    $masterConnection = New-TramavirelConnection $SqlServer 'master'
    $connection = [System.Data.SqlClient.SqlConnection]::new($masterConnection)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        try {
            $command.CommandText = "SELECT CONVERT(int, SERVERPROPERTY('ProductMajorVersion'))"
            if ([int]$command.ExecuteScalar() -ne 16) { throw 'SQL Server 2022 (major version 16) is required for this clean test.' }
            $command.CommandText = "SELECT IS_SRVROLEMEMBER('sysadmin')"
            if ($command.ExecuteScalar() -ne 1) { throw 'Use the Windows administrator of this dedicated development SQL instance to verify and create databases.' }
            $command.CommandText = 'SELECT name FROM sys.databases WHERE name IN (@auth,@clientes,@cobros,@oldAuth,@oldClientes,@oldCobros)'
            [void]$command.Parameters.AddWithValue('@auth', $services[0].Database)
            [void]$command.Parameters.AddWithValue('@clientes', $services[1].Database)
            [void]$command.Parameters.AddWithValue('@cobros', $services[2].Database)
            [void]$command.Parameters.AddWithValue('@oldAuth', 'OrqelithAuthDb')
            [void]$command.Parameters.AddWithValue('@oldClientes', 'OrqelithClientesDb')
            [void]$command.Parameters.AddWithValue('@oldCobros', 'OrqelithCobrosDb')
            $reader = $command.ExecuteReader()
            try { if ($reader.Read()) { throw 'A current or historical TRAMAVIREL database already exists. Use a new isolated instance; no migrations were run.' } }
            finally { $reader.Dispose() }
        } finally { $command.Dispose() }
    } finally { $connection.Dispose() }
}
Assert-FreshSqlInstance
Push-Location $root
try {
    $sdk = & dotnet --version
    if ($LASTEXITCODE -ne 0 -or $sdk -notmatch '^10\.0\.') { throw 'Install .NET 10 SDK.' }
    $node = & node --version
    if ($LASTEXITCODE -ne 0 -or $node -ne 'v26.13.1') { throw 'Install the reference Node.js 26.13.1 before running setup.' }
    & npm.cmd --version
    if ($LASTEXITCODE -ne 0) { throw 'npm is unavailable.' }
    & dotnet restore Orqelith.sln
    if ($LASTEXITCODE -ne 0) { throw 'NuGet restore failed.' }
    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Local EF tool restore failed.' }
    & dotnet build Orqelith.sln -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Backend build failed.' }
    Push-Location (Join-Path $root 'frontend')
    $oldHusky = $env:HUSKY
    try {
        # Do not install Git hooks on a ZIP or alter a clone's Git configuration.
        $env:HUSKY = '0'
        & npm.cmd ci
        if ($LASTEXITCODE -ne 0) { throw 'Frontend dependency installation failed.' }
        & npm.cmd run build
        if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed.' }
    } finally { $env:HUSKY = $oldHusky; Pop-Location }
    # Recheck after dependency restoration/build, before any database writes.
    Assert-FreshSqlInstance
    # Encrypt the generated JWT key with Windows DPAPI (current user); only inject cleartext into API processes.
    $protected = New-TramavirelProtectedKey
    $mfaDir = Join-Path $env:LOCALAPPDATA ('TRAMAVIREL\MfaKeys-' + [Guid]::NewGuid().ToString('N'))
    foreach ($service in $services) {
        $config = Get-Content -LiteralPath (Join-Path $root "$($service.Project)\appsettings.Development.example.json") -Raw | ConvertFrom-Json
        $config.ConnectionStrings.DefaultConnection = New-TramavirelConnection $SqlServer $service.Database
        $config.Jwt.Key = ''
        if ($service.Project -eq 'OrqelithAuth') {
            $config | Add-Member -NotePropertyName Mail -NotePropertyValue ([PSCustomObject]@{SecurityFlowsEnabled=$false}) -Force
            $config | Add-Member -NotePropertyName Security -NotePropertyValue ([PSCustomObject]@{MfaKeyDirectory=$mfaDir}) -Force
        }
        Write-TramavirelNewJson (Join-Path $root "$($service.Project)\appsettings.Development.json") $config
    }
    foreach ($service in $services) {
        $cs = Get-TramavirelLocalConnection $root $service
        $old = [Environment]::GetEnvironmentVariable($service.Env,'Process')
        try {
            [Environment]::SetEnvironmentVariable($service.Env,$cs,'Process')
            Write-Host "Applying existing migrations: $($service.Database)" -ForegroundColor Cyan
            & dotnet ef database update --project $service.Project --startup-project $service.Project --context $service.Context --configuration Release --no-build
            if ($LASTEXITCODE -ne 0) { throw "Migration failed for $($service.Database). Stop and review; do not delete or retry blindly." }
            $db = [System.Data.SqlClient.SqlConnection]::new($cs)
            try {
                $db.Open()
                $check = $db.CreateCommand()
                try {
                    $check.CommandText = 'SELECT COUNT(*) FROM dbo.__EFMigrationsHistory'
                    $actual = [int]$check.ExecuteScalar()
                    if ($actual -ne $service.Count) { throw "Unexpected migration count for $($service.Database): $actual." }
                    Write-Host "$($service.Database): $actual/$($service.Count) migrations." -ForegroundColor Green
                } finally { $check.Dispose() }
            } finally { $db.Dispose() }
        } finally { [Environment]::SetEnvironmentVariable($service.Env,$old,'Process') }
    }
    # The protected key file also marks a fully completed installation.
    Write-TramavirelNewJson $localFile ([PSCustomObject]@{ProtectedJwtKey=$protected})
} finally { $protected = $null; Pop-Location }
Write-Host 'TRAMAVIREL setup complete. Next: CREAR_ADMIN_GLOBAL_LOCAL.ps1, then INICIAR_LOCAL.ps1.' -ForegroundColor Green
