#Requires -Version 5.1
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:passed = 0
function Assert-True([bool]$Condition, [string]$Description) {
    if (-not $Condition) { throw "FAIL: $Description" }
    $script:passed++
    Write-Host "PASS: $Description" -ForegroundColor Green
}
function Assert-Throws([scriptblock]$Action, [string]$Description) {
    $failed = $false
    try { & $Action | Out-Null } catch { $failed = $true }
    Assert-True $failed $Description
}
foreach ($name in 'LOCAL_CONFIG.ps1','SETUP_WINDOWS.ps1','INICIAR_LOCAL.ps1','CREAR_ADMIN_GLOBAL_LOCAL.ps1','ROTAR_JWT_LOCAL_SEGURO.ps1','TEST_LOCAL_SETUP.ps1') {
    $tokens = $null; $errors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $name),[ref]$tokens,[ref]$errors)
    Assert-True ($errors.Count -eq 0) "Parse $name"
}
$services = @(Get-TramavirelServices)
Assert-True ($services.Count -eq 3) 'Three services'
Assert-True ((($services | ForEach-Object { $_.Database }) -join ',') -ceq 'TramavirelAuthDb,TramavirelClientesDb,TramavirelCobrosDb') 'New database names'
foreach ($service in $services) {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new((New-TramavirelConnection 'localhost\SQLEXPRESS' $service.Database))
    Assert-True ($builder['Data Source'] -ceq 'localhost\SQLEXPRESS' -and $builder['Initial Catalog'] -ceq $service.Database -and $builder['Integrated Security'] -and $builder['Encrypt'] -and $builder['TrustServerCertificate']) "Local encrypted Windows SQL connection: $($service.Project)"
}
Assert-Throws { New-TramavirelConnection 'remote.example' 'master' } 'Remote SQL refused'
Assert-Throws { New-TramavirelConnection 'localhost;Password=x' 'master' } 'Connection-string injection refused'
$old = $env:AUTH_DB_CONNECTION_STRING
try {
    $env:AUTH_DB_CONNECTION_STRING = 'test-only'
    Assert-Throws { Assert-TramavirelEnvironment $root } 'Inherited database override refused'
} finally { $env:AUTH_DB_CONNECTION_STRING = $old }
$temporary = Join-Path ([IO.Path]::GetTempPath()) ('TRAMAVIREL-SetupTest-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($temporary)
try {
    [void][IO.Directory]::CreateDirectory((Join-Path $temporary 'OrqelithAuth'))
    $config = Join-Path $temporary 'OrqelithAuth\appsettings.Development.json'
    $keyFile = Join-Path $temporary 'secrets.tramavirel.json'
    $service = $services[0]
    Write-TramavirelNewJson $config @{ConnectionStrings=@{DefaultConnection=(New-TramavirelConnection 'localhost' $service.Database)}}
    Assert-Throws { Write-TramavirelNewJson $config @{Changed=$true} } 'Existing configuration cannot be overwritten'
    Assert-Throws { Test-TramavirelFreshConfiguration $temporary } 'Partial setup without key refused'
    $protected = New-TramavirelProtectedKey
    Write-TramavirelNewJson $keyFile @{ProtectedJwtKey=$protected}
    $key = Get-TramavirelLocalKey $temporary
    Assert-True (([Convert]::FromBase64String($key)).Length -eq 48 -and $key -cne $protected) 'DPAPI key roundtrip'
    Assert-True ((Get-TramavirelLocalKey $temporary) -ceq $key) 'Key persists across reads'
    Assert-True (Test-TramavirelFreshConfiguration $temporary) 'Completed configuration recognized'
    $connection = [System.Data.SqlClient.SqlConnectionStringBuilder]::new((Get-TramavirelLocalConnection $temporary $service))
    Assert-True ($connection['Initial Catalog'] -ceq $service.Database) 'Reads only correct local database'
    # Only modify this test fixture, never actual project configuration.
    @{ConnectionStrings=@{DefaultConnection=(New-TramavirelConnection 'localhost' 'OtherDb')}} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $config
    Assert-Throws { Get-TramavirelLocalConnection $temporary $service } 'Wrong database refused'
    $key = $null
    $protected = $null
} finally { Remove-Item -LiteralPath $temporary -Recurse -Force }
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
try {
    $listener.Start()
    $port = ([Net.IPEndPoint]$listener.LocalEndpoint).Port
    Assert-Throws { Assert-TramavirelPorts @($port) } 'Occupied port refused without terminating listener'
    Assert-True ($listener.LocalEndpoint.Port -eq $port) 'Listener preserved'
} finally { $listener.Stop() }
Write-Host "All $script:passed installer checks passed. SQL Server and application runtime were not exercised." -ForegroundColor Green
