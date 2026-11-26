[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Root)
$ErrorActionPreference='Stop'
$Root=(Resolve-Path -LiteralPath $Root).Path
if (!(Test-Path -LiteralPath (Join-Path $Root 'Orqelith.sln')) -or !(Test-Path -LiteralPath (Join-Path $Root '.git'))) {throw 'Expected Orqelith Git repository.'}
foreach ($marker in @('OrqelithAuth/OrqelithAuth.csproj','OrqelithClientes/OrqelithClientes.csproj','OrqelithCobros/OrqelithCobros.csproj')) {
    if (!(Test-Path -LiteralPath (Join-Path $Root $marker) -PathType Leaf)) {throw 'Expected Orqelith project structure.'}
}
$gitRoot = git -C $Root rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace([string]$gitRoot)) {throw 'Invalid Git root.'}
if (-not [IO.Path]::GetFullPath([string]$gitRoot).TrimEnd('\').Equals([IO.Path]::GetFullPath($Root).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {throw 'Expected repository root.'}
$scanner=Get-Command gitleaks -ErrorAction Stop
Push-Location $Root
try {
    & $scanner.Source git . '--log-opts=--all' '--redact=100' '--no-banner'
    if ($LASTEXITCODE -ne 0) {throw 'Gitleaks history scan failed. Review redacted results.'}
    & $scanner.Source dir . '--redact=100' '--no-banner'
    if ($LASTEXITCODE -ne 0) {throw 'Gitleaks directory scan failed. Review redacted results.'}
} finally {Pop-Location}
