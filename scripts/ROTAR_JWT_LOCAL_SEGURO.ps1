param([string]$Proyecto = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path)
$ErrorActionPreference = 'Stop'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Falta SDK dotnet.' }
if (([Environment]::GetEnvironmentVariable('Jwt__Key','User')) -or
    ([Environment]::GetEnvironmentVariable('Jwt__Key','Machine')) -or
    ($env:Jwt__Key)) {
 throw 'Ya hay Jwt__Key en entorno global/proceso. Esta configuración tiene prioridad sobre User Secrets. No la borraré por seguridad. Revísala antes de continuar.'
}
$projects = @('OrqelithAuth','OrqelithClientes','OrqelithCobros')
foreach ($name in $projects) {
  if (-not (Test-Path (Join-Path $Proyecto "$name\$name.csproj"))) { throw "Proyecto no encontrado: $name" }
}
$generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 64
try { $generator.GetBytes($bytes) } finally { $generator.Dispose() }
$key = [Convert]::ToBase64String($bytes)
try {
  foreach ($name in $projects) {
    $csproj = Join-Path $Proyecto "$name\$name.csproj"
    $xml = Get-Content -LiteralPath $csproj -Raw
    if ($xml -notmatch '<UserSecretsId>') {
      & dotnet user-secrets init --project $csproj | Out-Null
      if ($LASTEXITCODE -ne 0) { throw "Error iniciando User Secrets: $name" }
    }
    & dotnet user-secrets set 'Jwt:Key' $key --project $csproj | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Error guardando JWT de $name" }
  }
  Write-Host 'Clave JWT local renovada en User Secrets de los TRES proyectos. El valor NO se mostró.'
  Write-Host 'Se agregaron identificadores NO secretos UserSecretsId a .csproj cuando faltaban.'
  Write-Host 'Reinicia Visual Studio y las APIs. Los JWT anteriores dejarán de ser válidos.'
  Write-Host 'User Secrets aplica en Development. Para Docker/producción define el secreto separado mediante entorno seguro.'
} finally { $key = $null; [Array]::Clear($bytes,0,$bytes.Length) }
