#Requires -Version 5.1
# Shared helpers for isolated TRAMAVIREL fresh installations on Windows.
function Get-TramavirelServices {
    @(
        @{ Project='OrqelithAuth'; Database='TramavirelAuthDb'; Context='AuthDbContext'; Env='TRAMAVIREL_AUTH_DB_CONNECTION_STRING'; Port=5101; Count=20 },
        @{ Project='OrqelithClientes'; Database='TramavirelClientesDb'; Context='ClientesDbContext'; Env='TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING'; Port=5102; Count=8 },
        @{ Project='OrqelithCobros'; Database='TramavirelCobrosDb'; Context='CobrosDbContext'; Env='TRAMAVIREL_COBROS_DB_CONNECTION_STRING'; Port=5103; Count=10 }
    )
}
# Compile all applications before starting any process that may load shared assemblies.
function Build-TramavirelServices([string]$Root, [object[]]$Services, [string]$Configuration, [switch]$NoRestore) {
    foreach ($service in $Services) {
        $projectPath = Join-Path $Root "$($service.Project)\$($service.Project).csproj"
        $buildArguments = @('build', $projectPath, '--configuration', $Configuration, '-m:1')
        if ($NoRestore) { $buildArguments += '--no-restore' }
        Write-Host "Compilando $($service.Project) ($Configuration)..." -ForegroundColor Cyan
        & dotnet @buildArguments
        if ($LASTEXITCODE -ne 0) {
            throw "No se pudo compilar $($service.Project). No se iniciaron las aplicaciones. Revisa el primer error de compilacion."
        }
    }
}
# Compare source and database migration identities, not just the number of rows.
function Get-TramavirelMigrationIds([string]$Root, $Service) {
    $directory = Join-Path $Root "$($Service.Project)\Migrations"
    $ids = @(Get-ChildItem -LiteralPath $directory -File -Filter '*.cs' -ErrorAction Stop |
        Where-Object { $_.Name -match '^\d{14}_[A-Za-z0-9_]+\.cs$' } |
        ForEach-Object { $_.BaseName } | Sort-Object)
    if ($ids.Count -ne $Service.Count) {
        throw "Unexpected source migration inventory for $($Service.Project): $($ids.Count)/$($Service.Count). No migrations were started by this check."
    }
    return $ids
}
function Test-TramavirelMigrationHistory([string[]]$Expected, [string[]]$Actual) {
    if ($Expected.Count -ne $Actual.Count) { return $false }
    for ($i = 0; $i -lt $Expected.Count; $i++) {
        if ($Expected[$i] -cne $Actual[$i]) { return $false }
    }
    return $true
}
function Assert-TramavirelAppliedMigrations([string]$Root, $Service) {
    $expected = @(Get-TramavirelMigrationIds $Root $Service)
    $connection = [System.Data.SqlClient.SqlConnection]::new((Get-TramavirelLocalConnection $Root $Service))
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        try {
            $command.CommandText = 'SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId'
            $actual = New-Object 'System.Collections.Generic.List[string]'
            $reader = $command.ExecuteReader()
            try { while ($reader.Read()) { $actual.Add($reader.GetString(0)) } }
            finally { $reader.Dispose() }
            if (-not (Test-TramavirelMigrationHistory $expected ($actual.ToArray()))) {
                throw "Migration history mismatch for $($Service.Project). Review the database and authorize any necessary migration separately."
            }
        } finally { $command.Dispose() }
    } finally { $connection.Dispose() }
}
function New-TramavirelConnection([string]$Server, [string]$Database) {
    if ($Server -notmatch '^(localhost|127\.0\.0\.1|\.|\(local\))(\\[A-Za-z0-9_-]+)?$') {
        throw 'Use a local SQL Server instance, e.g. localhost\SQLEXPRESS.'
    }
    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    # Canonical indexer keys work in Windows PowerShell 5.1 (unlike adapted properties).
    $builder['Data Source'] = $Server
    $builder['Initial Catalog'] = $Database
    $builder['Integrated Security'] = $true
    $builder['Encrypt'] = $true
    $builder['TrustServerCertificate'] = $true
    $builder['Connect Timeout'] = 15
    return $builder.ToString()
}
function Assert-TramavirelEnvironment([string]$Root) {
    # Do not overwrite another installation's process or persistent settings.
    $names = @(Get-ChildItem Env: | Where-Object {
        $_.Name -match '^(TRAMAVIREL_AUTH_DB_CONNECTION_STRING|TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING|TRAMAVIREL_COBROS_DB_CONNECTION_STRING|URLS|DOTNET_ENVIRONMENT|ORQ_BOOTSTRAP_EMAIL|ORQ_BOOTSTRAP_PASSWORD)$|^(Jwt|ConnectionStrings|Security|Mail|Services|RateLimit|Kestrel|AllowedHosts)(:|__|$)|^ASPNETCORE_'
    } | ForEach-Object { $_.Name })
    if ($names.Count -gt 0) { throw ('Conflicting environment variables (names only): ' + ($names -join ', ') + '. Use a clean Windows account/terminal; no settings were removed.') }
    foreach ($service in (Get-TramavirelServices)) {
        [xml]$project = Get-Content -LiteralPath (Join-Path $Root "$($service.Project)\$($service.Project).csproj") -Raw
        $id = [string]$project.Project.PropertyGroup.UserSecretsId
        if ($id -and (Test-Path -LiteralPath (Join-Path $env:APPDATA "Microsoft\UserSecrets\$id\secrets.json"))) {
            throw "Shared User Secrets exist for $($service.Project). Use a clean Windows account. No secrets were changed."
        }
    }
}
function Assert-TramavirelPorts([int[]]$Ports) {
    $used = @([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() | Where-Object { $_.Port -in $Ports } | ForEach-Object { $_.Port } | Sort-Object -Unique)
    if ($used.Count -gt 0) { throw ('Ports already in use: ' + ($used -join ', ') + '. Stop only your own application; no processes were terminated.') }
}
function Write-TramavirelNewJson([string]$Path, $Value) {
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes(($Value | ConvertTo-Json -Depth 25) + [Environment]::NewLine)
    $stream = [IO.File]::Open($Path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() }
}
function Get-TramavirelLocalConnection([string]$Root, $Service) {
    $path = Join-Path $Root "$($Service.Project)\appsettings.Development.json"
    $config = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new([string]$config.ConnectionStrings.DefaultConnection)
    if ($builder['Initial Catalog'] -cne $Service.Database -or -not $builder['Integrated Security']) {
        throw "Unexpected local database configuration for $($Service.Project)."
    }
    # Rebuild from the verified local server and approved database; do not pass through arbitrary options.
    return (New-TramavirelConnection ([string]$builder['Data Source']) $Service.Database)
}
function New-TramavirelProtectedKey {
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $secure = ConvertTo-SecureString -String ([Convert]::ToBase64String($bytes)) -AsPlainText -Force
    try { return (ConvertFrom-SecureString -SecureString $secure) }
    finally { $secure.Dispose(); [Array]::Clear($bytes,0,$bytes.Length) }
}
function Get-TramavirelLocalKey([string]$Root) {
    $local = Get-Content -LiteralPath (Join-Path $Root 'secrets.tramavirel.json') -Raw | ConvertFrom-Json
    $secure = ConvertTo-SecureString -String ([string]$local.ProtectedJwtKey) -ErrorAction Stop
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try {
        $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
        if ($key -notmatch '^[A-Za-z0-9+/]{64}$') { throw 'Invalid local JWT key format.' }
        return $key
    }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr); $secure.Dispose() }
}
function Set-TramavirelLocalEnvironment([string]$Root, $Service) {
    Assert-TramavirelEnvironment $Root
    $connection = Get-TramavirelLocalConnection $Root $Service
    $key = Get-TramavirelLocalKey $Root
    if ([Text.Encoding]::UTF8.GetByteCount($key) -lt 32) { throw 'Invalid local JWT key.' }
    [Environment]::SetEnvironmentVariable($Service.Env, $connection, 'Process')
    $env:Jwt__Key = $key
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $key = $null
}
function Test-TramavirelFreshConfiguration([string]$Root) {
    if (Test-Path -LiteralPath (Join-Path $Root 'secrets.tramavirel.json') -PathType Leaf) { return $true }
    foreach ($service in (Get-TramavirelServices)) {
        $path = Join-Path $Root "$($service.Project)\appsettings.Development.json"
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            $config = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
            if ([string]$config.ConnectionStrings.DefaultConnection -match 'Tramavirel(Auth|Clientes|Cobros)Db') {
                throw 'Fresh installation key file is missing. Restore the original local file; do not generate a replacement blindly.'
            }
        }
    }
    return $false
}
