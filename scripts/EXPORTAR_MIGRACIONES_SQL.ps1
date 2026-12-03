#Requires -Version 5.1
# Generates reviewable SQL only. Does not connect to databases or execute SQL.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not (Test-Path (Join-Path $root 'Orqelith.sln') -PathType Leaf)) { throw 'Solucion no encontrada.' }
$out = Join-Path (Join-Path $env:USERPROFILE 'Downloads') ('TRAMAVIREL_SQL_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out -ErrorAction Stop | Out-Null
$targets = @(
    @{ Project='OrqelithAuth'; Context='AuthDbContext'; Variable='TRAMAVIREL_AUTH_DB_CONNECTION_STRING' },
    @{ Project='OrqelithClientes'; Context='ClientesDbContext'; Variable='TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING' },
    @{ Project='OrqelithCobros'; Context='CobrosDbContext'; Variable='TRAMAVIREL_COBROS_DB_CONNECTION_STRING' }
)
Push-Location $root
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'EF tool restore failed.' }
    foreach ($target in $targets) {
        $previous = [Environment]::GetEnvironmentVariable($target.Variable, 'Process')
        try {
            # Design-time factories only build models; use a synthetic connection as defense in depth.
            [Environment]::SetEnvironmentVariable($target.Variable, 'Server=localhost,1;Database=OrqelithDesignOnly;Integrated Security=True;Connect Timeout=1;', 'Process')
            $file = Join-Path $out ($target.Project + '.sql')
            dotnet ef migrations script --idempotent --project $target.Project --startup-project $target.Project --context $target.Context --output $file
            if ($LASTEXITCODE -ne 0 -or -not (Test-Path $file -PathType Leaf)) { throw ('Export failed: ' + $target.Project) }
        } finally { [Environment]::SetEnvironmentVariable($target.Variable, $previous, 'Process') }
    }
    Get-ChildItem -LiteralPath $out -Filter '*.sql' -File | Get-FileHash -Algorithm SHA256 | Select-Object Path, Hash
    Write-Host ('Generated SQL only (no migration executed): ' + $out)
} finally { Pop-Location }
