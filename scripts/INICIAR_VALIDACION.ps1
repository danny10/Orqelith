#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Existing','Prepare','Transition','Final')][string]$JwtMode = 'Existing',
    [string]$JwtKid = '',
    [string[]]$JwtAcceptedKids = @(),
    [string]$JwtLegacyUntilUtc = ''
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if ((Split-Path -Leaf $root) -ne 'Orqelith_Validacion' -or -not (Test-Path -LiteralPath (Join-Path $root 'Orqelith.sln') -PathType Leaf)) { throw 'Este script solo inicia Orqelith_Validacion.' }
if (-not $env:LOCALAPPDATA) { throw 'LOCALAPPDATA no disponible. Usa el mismo usuario Windows de validacion.' }
$keyDir = Join-Path $env:LOCALAPPDATA 'Orqelith\MfaKeysValidacion'
if (-not (Test-Path -LiteralPath $keyDir -PathType Container) -or -not (Get-ChildItem -LiteralPath $keyDir -Filter 'key-*.xml' -File | Select-Object -First 1)) { throw 'No se encontro el almacen MFA existente de validacion. No se crearan claves ni se iniciaran servicios.' }
. (Join-Path $PSScriptRoot 'JWT_RS256_VALIDACION.ps1')
if ($JwtMode -ceq 'Final') { $JwtLegacyUntilUtc = '' }
Assert-TramavirelJwtSelection $root $JwtMode $JwtKid $JwtAcceptedKids $JwtLegacyUntilUtc
$services = @(
    @{ Name='OrqelithAuth'; Port=5101; Variable='TRAMAVIREL_AUTH_DB_CONNECTION_STRING'; Database='OrqelithAuthValidacion' },
    @{ Name='OrqelithClientes'; Port=5102; Variable='TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING'; Database='OrqelithClientesValidacion' },
    @{ Name='OrqelithCobros'; Port=5103; Variable='TRAMAVIREL_COBROS_DB_CONNECTION_STRING'; Database='OrqelithCobrosValidacion' }
)
# Validate all profiles before opening any child process; no profile overrides to connection or key store.
foreach ($s in $services) {
    $profilePath = Join-Path $root ($s.Name + '\Properties\launchSettings.json')
    $profile = (Get-Content -LiteralPath $profilePath -Raw | ConvertFrom-Json).profiles.http
    if (-not $profile -or $profile.commandName -ne 'Project' -or $profile.applicationUrl -ne ('http://localhost:' + $s.Port) -or $profile.environmentVariables.ASPNETCORE_ENVIRONMENT -ne 'Development') { throw "Perfil http inesperado: $($s.Name)." }
    if ($profile.commandLineArgs) { throw "El perfil de $($s.Name) tiene argumentos adicionales. Revisar antes de iniciar." }
    $overrides = @($profile.environmentVariables.PSObject.Properties.Name | Where-Object { $_ -ne 'ASPNETCORE_ENVIRONMENT' })
    if ($overrides.Count -gt 0) { throw "El perfil de $($s.Name) tiene variables adicionales. Revisar antes de iniciar validacion." }
    if (Get-NetTCPConnection -State Listen -LocalPort $s.Port -ErrorAction SilentlyContinue) { throw "Puerto $($s.Port) ocupado. Deten los servicios anteriores antes de iniciar." }
    # Read-only preflight: ensure the explicitly selected database is accessible before launching.
    $connString = 'Server=localhost;Database=' + $s.Database + ';Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=5;'
    $db = New-Object System.Data.SqlClient.SqlConnection -ArgumentList $connString
    try {
        $db.Open()
        $cmd = $db.CreateCommand()
        try {
            $cmd.CommandTimeout = 5
            $cmd.CommandText = 'SELECT DB_NAME()'
            if ([string]($cmd.ExecuteScalar()) -ne $s.Database) { throw 'La base efectiva no es la esperada.' }
            if ($s.Name -eq 'OrqelithAuth') {
                $cmd.CommandText = "SELECT CASE WHEN COL_LENGTH('dbo.Usuario','CUENTA_PERSONAL') IS NULL THEN 0 ELSE 1 END"
                if ([int]($cmd.ExecuteScalar()) -ne 1) { throw 'La base Auth de validacion no tiene el esquema esperado. No se ejecutaran migraciones.' }
                $cmd.CommandText = "SELECT CASE WHEN OBJECT_ID('dbo.PasswordRecoveryRequest','U') IS NULL THEN 0 ELSE 1 END"
                if ([int]($cmd.ExecuteScalar()) -ne 1) { throw 'Falta la migracion de recuperacion persistente. No se ejecutaran migraciones.' }
            }
        } finally { $cmd.Dispose() }
    } finally { $db.Dispose() }
    Write-Host "Preflight SQL: $($s.Database) OK."
}
$escapedRoot = $root.Replace("'","''")
$escapedKeys = $keyDir.Replace("'","''")
foreach ($s in $services) {
    $conn = 'Server=localhost;Database=' + $s.Database + ';Trusted_Connection=True;TrustServerCertificate=True;'
    $lines = @(
        "Set-Location -LiteralPath '$escapedRoot'",
        '$env:ASPNETCORE_ENVIRONMENT = ''Development''',
        '$env:DOTNET_ENVIRONMENT = ''Development''',
        ('$env:' + $s.Variable + " = '$conn'"),
        ('$env:Security__MfaKeyDirectory = ' + "'$escapedKeys'"),
        '$env:Auth__BaseUrl = ''http://localhost:5101/''',
        '$env:Services__ClientesBaseUrl = ''http://localhost:5102/''',
        "`$ErrorActionPreference = 'Stop'"
    )
    if ($JwtMode -cne 'Existing') {
        $kidList = ($JwtAcceptedKids | ForEach-Object { "'$_'" }) -join ','
        # Values are already validated; no key material is included in the command line.
        $lines += @(
            ". '$escapedRoot\scripts\JWT_RS256_VALIDACION.ps1'",
            "try { Set-TramavirelJwtProcessConfiguration '$escapedRoot' '$($s.Name)' '$JwtMode' '$JwtKid' @($kidList) '$JwtLegacyUntilUtc'; dotnet run --project .\$($s.Name) --launch-profile http } finally { Clear-TramavirelJwtProcessConfiguration }"
        )
    } else {
        $lines += ('dotnet run --project .\' + $s.Name + ' --launch-profile http')
    }
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes(($lines -join "`r`n")))
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-EncodedCommand',$encoded) | Out-Null
    Write-Host "Iniciando $($s.Name) | $($s.Database) | localhost:$($s.Port)."
}
Write-Host 'Verifica readiness de los tres servicios antes de probar. Se conserva el key ring MFA; el modo JWT fue seleccionado explicitamente; no se ejecutan migraciones.'
