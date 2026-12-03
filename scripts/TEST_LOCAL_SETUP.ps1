#Requires -Version 5.1
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
. (Join-Path $PSScriptRoot 'BOOTSTRAP_INPUT.ps1')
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
foreach ($name in 'LOCAL_CONFIG.ps1','BOOTSTRAP_INPUT.ps1','SETUP_WINDOWS.ps1','INICIAR_LOCAL.ps1','CREAR_ADMIN_GLOBAL_LOCAL.ps1','ROTAR_JWT_LOCAL_SEGURO.ps1','01_PrepararBases.ps1','TEST_LOCAL_SETUP.ps1') {
    $tokens = $null; $errors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $name),[ref]$tokens,[ref]$errors)
    Assert-True ($errors.Count -eq 0) "Parse $name"
}
# Synthetic inputs only; never use or print a real password.
$valid = 'TestOnly!24Zq'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors $valid).Count -eq 0) 'Valid bootstrap password'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors 'A1!b').Count -gt 0) 'Short password refused'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors 'TestOnly!Zqzz').Count -gt 0) 'Missing ASCII digit refused'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors 'testonly!24zq').Count -gt 0) 'Missing ASCII uppercase refused'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors 'TESTONLY!24ZQ').Count -gt 0) 'Missing ASCII lowercase refused'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors 'TestOnly24Zq').Count -gt 0) 'Missing non-alphanumeric refused'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors 'AaAaAaAaAaAa').Count -eq 3) 'Case-sensitive distinct character count'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors '').Count -eq 6) 'Empty password refused'
Assert-True (@(Get-TramavirelBootstrapPasswordErrors '            ').Count -gt 0) 'Whitespace-only refused'
Assert-True (Test-TramavirelBootstrapPasswordMatch $valid $valid) 'Exact confirmation accepted'
Assert-True (-not (Test-TramavirelBootstrapPasswordMatch $valid 'testOnly!24Zq')) 'Case mismatch refused'
Assert-True (-not (Test-TramavirelBootstrapPasswordMatch $valid ($valid + ' '))) 'Trailing space mismatch refused'
$valid = $null
$services = @(Get-TramavirelServices)
Assert-True ($services.Count -eq 3) 'Three services'
Assert-True ((($services | ForEach-Object { $_.Count }) -join ',') -ceq '20,8,10') 'Expected current migration counts'
foreach ($service in $services) {
    $ids = @(Get-TramavirelMigrationIds $root $service)
    Assert-True ($ids.Count -eq $service.Count) "Migration inventory: $($service.Project)"
}
Assert-True ((Get-TramavirelMigrationIds $root $services[0]) -contains '20261130190000_MfaReplayAndRecovery') 'Auth MFA migration present'
Assert-True ((Get-TramavirelMigrationIds $root $services[0]) -contains '20261201100000_DurablePasswordRecovery') 'Auth durable recovery migration present'
Assert-True ((Get-TramavirelMigrationIds $root $services[2]) -contains '20261130230000_FinancialIntegrityConstraints') 'Cobros financial integrity migration present'
Assert-True (Test-TramavirelMigrationHistory @('one','two') @('one','two')) 'Exact migration history accepted'
Assert-True (-not (Test-TramavirelMigrationHistory @('one','two') @('one','other'))) 'Wrong migration ID rejected despite same count'
Assert-True (-not (Test-TramavirelMigrationHistory @('one','two') @('one'))) 'Pending migration rejected'
Assert-True (-not (Test-TramavirelMigrationHistory @('one') @('one','two'))) 'Unexpected migration rejected'
$legacySetup = Get-Content -LiteralPath (Join-Path $PSScriptRoot '01_PrepararBases.ps1') -Raw
Assert-True ($legacySetup -notmatch 'dotnet ef|SetEnvironmentVariable|Set-Content') 'Legacy setup cannot migrate or overwrite configuration directly'
$rotation = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'ROTAR_JWT_LOCAL_SEGURO.ps1') -Raw
Assert-True ($rotation -notmatch 'dotnet user-secrets (set|init)') 'Rotation never passes key in command line or changes shared User Secrets' 
# Exercise the build sequence with a scoped mock, never compiling or starting an API.
& {
    $calls = New-Object 'System.Collections.Generic.List[string]'
    $oldExitCode = $global:LASTEXITCODE
    $failOn = ''
    function dotnet {
        $calls.Add(($args -join '|'))
        if ($failOn -and $args[1] -like "*$failOn.csproj") { $global:LASTEXITCODE = 1 }
        else { $global:LASTEXITCODE = 0 }
    }
    try {
        Build-TramavirelServices -Root $root -Services $services -Configuration Release -NoRestore
        Assert-True ($calls.Count -eq 3) 'All three builds completed sequentially'
        for ($i = 0; $i -lt $services.Count; $i++) {
            $expectedPath = Join-Path $root "$($services[$i].Project)\$($services[$i].Project).csproj"
            Assert-True ($calls[$i] -ceq "build|$expectedPath|--configuration|Release|-m:1|--no-restore") "Build order and arguments: $($services[$i].Project)"
        }
        $calls.Clear()
        Build-TramavirelServices -Root $root -Services $services -Configuration Debug
        Assert-True ($calls.Count -eq 3 -and $calls[0] -like '*|--configuration|Debug|-m:1') 'Existing installation uses Debug with restore'
        $calls.Clear()
        $failOn = 'OrqelithClientes'
        Assert-Throws { Build-TramavirelServices -Root $root -Services $services -Configuration Release -NoRestore } 'Build failure aborts startup sequence'
        Assert-True ($calls.Count -eq 2) 'No subsequent build after failure'
    } finally { $global:LASTEXITCODE = $oldExitCode }
}
$startupSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'INICIAR_LOCAL.ps1') -Raw
Assert-True ($startupSource.Contains('Build-TramavirelServices -Root') -and $startupSource.Contains('Start-TramavirelTerminal $command') -and $startupSource.IndexOf('Build-TramavirelServices -Root') -lt $startupSource.IndexOf('Start-TramavirelTerminal $command')) 'Builds precede terminal launches outside validation delegation (source check)'
Assert-True ($startupSource.Contains('INICIAR_VALIDACION.ps1')) 'Validation-specific startup preserved'
Assert-True ($startupSource.Contains('Assert-TramavirelAppliedMigrations')) 'Fresh startup checks schema before launch' 
Assert-True (([regex]::Matches($startupSource, 'dotnet run --project [^\r\n]+? --no-build')).Count -eq 2) 'Both launch paths disable builds (source check)'
Assert-True ((($services | ForEach-Object { $_.Database }) -join ',') -ceq 'TramavirelAuthDb,TramavirelClientesDb,TramavirelCobrosDb') 'New database names'
foreach ($service in $services) {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new((New-TramavirelConnection 'localhost\SQLEXPRESS' $service.Database))
    Assert-True ($builder['Data Source'] -ceq 'localhost\SQLEXPRESS' -and $builder['Initial Catalog'] -ceq $service.Database -and $builder['Integrated Security'] -and $builder['Encrypt'] -and $builder['TrustServerCertificate']) "Local encrypted Windows SQL connection: $($service.Project)"
}
Assert-Throws { New-TramavirelConnection 'remote.example' 'master' } 'Remote SQL refused'
Assert-Throws { New-TramavirelConnection 'localhost;Password=x' 'master' } 'Connection-string injection refused'
$old = $env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING
try {
    $env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING = 'test-only'
    Assert-Throws { Assert-TramavirelEnvironment $root } 'Inherited database override refused'
} finally { $env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING = $old }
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
