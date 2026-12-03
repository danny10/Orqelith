#Requires -Version 5.1
[CmdletBinding()]
param([string]$Kid = ('rsa-' + [Guid]::NewGuid().ToString('N')))
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'JWT_RS256_VALIDACION.ps1')
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
Assert-TramavirelJwtKid $Kid
$dir = Get-TramavirelJwtDirectory $root
$publicPath = Join-Path $dir ($Kid + '.public.json')
$privatePath = Join-Path $dir ($Kid + '.private.dpapi')
$refreshPath = Join-Path $dir 'refresh.dpapi'
if ((Test-Path -LiteralPath $publicPath) -or (Test-Path -LiteralPath $privatePath)) { throw 'kid existente. No se sobrescriben claves.' }
if ((Read-Host 'Crear claves privadas de Validacion fuera del repositorio. Escriba CREAR RSA') -cne 'CREAR RSA') { throw 'Cancelado.' }
$null = [IO.Directory]::CreateDirectory($dir)
# Node is already part of the approved stack. Capture stdout in memory; never print it.
$generator = @'
const { generateKeyPairSync, randomBytes } = require('node:crypto');
const { publicKey, privateKey } = generateKeyPairSync('rsa', {
    modulusLength: 3072,
    publicKeyEncoding: { type: 'spki', format: 'der' },
    privateKeyEncoding: { type: 'pkcs8', format: 'der' }
});
process.stdout.write(JSON.stringify({ publicKey: publicKey.toString('base64'), privateKey: privateKey.toString('base64'), refresh: randomBytes(48).toString('base64') }));
'@
function Write-ProtectedNewFile([string]$Path, [string]$Value) {
    $secure = ConvertTo-SecureString -String $Value -AsPlainText -Force
    try { $encoded = ConvertFrom-SecureString -SecureString $secure }
    finally { $secure.Dispose() }
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes($encoded)
    $stream = [IO.File]::Open($Path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose(); [Array]::Clear($bytes, 0, $bytes.Length) }
}
try {
    $json = & node -e $generator
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo generar material RSA.' }
    $material = $json | ConvertFrom-Json
    if (-not $material.privateKey -or -not $material.publicKey -or -not $material.refresh) { throw 'Material RSA incompleto.' }
    # Private key and refresh secret are encrypted with Windows current-user DPAPI.
    # On RSA key rotation, preserve the refresh secret exactly; only generate it for the first key.
    if (-not (Test-Path -LiteralPath $refreshPath)) { Write-ProtectedNewFile $refreshPath $material.refresh }
    Write-ProtectedNewFile $privatePath $material.privateKey
    Write-TramavirelNewJson $publicPath ([PSCustomObject]@{ Kid=$Kid; PublicKey=$material.publicKey })
} finally { $material = $null; $json = $null }
Write-Host "Material RSA preparado para kid $Kid. No se modificaron configuraciones ni se iniciaron APIs."
Write-Host 'Conserve las claves y el respaldo cifrado fuera del repositorio; no comparta los archivos privados.'
