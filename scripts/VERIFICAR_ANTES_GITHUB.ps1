param(
  [string]$Proyecto = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path,
  [string]$Informe = (Join-Path $PSScriptRoot 'REPORTE_GIT_LOCAL.txt')
)
$ErrorActionPreference = 'Stop'
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'Instala Git para listar los archivos; no se hizo ninguna modificación.' }
if (-not (Test-Path (Join-Path $Proyecto 'Orqelith.sln'))) { throw 'Ruta incorrecta: Orqelith.sln no existe en el proyecto indicado.' }
& git -C $Proyecto rev-parse --is-inside-work-tree 1>$null 2>$null
if ($LASTEXITCODE -ne 0) { throw 'Todavía no se ha inicializado Git. No haré git init automáticamente. Cuando decidas hacerlo, vuelve a ejecutar esta comprobación.' }
$tracked = @(& git -C $Proyecto ls-files --cached)
$untracked = @(& git -C $Proyecto ls-files --others --exclude-standard)
$all = @($tracked + $untracked | Where-Object { $_ } | Sort-Object -Unique)
$bad = New-Object System.Collections.Generic.List[string]
$danger = '(?i)(^|/)(\.env$|\.env\.(?!example)|\.vs[^/]*|bin/|obj/|TestResults/|backups?/|appsettings\.(Development|Production|Staging|Local)\.json$)|\.(bak|mdf|ldf|zip|7z|rar|pfx|pem|key)$'
foreach ($rel in $all) {
  if ($rel -match $danger) { $bad.Add("ARCHIVO_PRIVADO: $rel"); continue }
  $abs = Join-Path $Proyecto ($rel -replace '/', '\')
  if (-not (Test-Path -LiteralPath $abs -PathType Leaf)) { continue }
  if ((Get-Item -LiteralPath $abs).Length -gt 4000000) { $bad.Add("ARCHIVO_GRANDE_POR_REVISAR: $rel"); continue }
  if ($rel -match '(?i)\.(cs|json|md|txt|ps1|yml|yaml|xml|config|example)$|(^|/)(Dockerfile|\.gitignore|\.dockerignore)$') {
    $txt = Get-Content -LiteralPath $abs -Raw -ErrorAction SilentlyContinue
    if ($null -eq $txt) { continue }
    # Only flag likely credentials, not variable names used in ordinary code.
    if ($rel -match '(?i)(\.env\.example|appsettings(\.Development)?(\.example)?\.json)$') {
      if ($txt -match '(?m)^\s*(SQL_SA_PASSWORD|JWT_KEY)\s*=\s*\S+' -or
          $txt -match '(?i)"Key"\s*:\s*"[^"\s]{16,}"' -or
          $txt -match '(?i)"DefaultConnection"\s*:\s*"[^"\r\n]*(Password|Pwd)\s*=') {
        $bad.Add("POSIBLE_SECRETO_EN_CONFIGURACION: $rel")
      }
    }
    if ($txt -match '-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----') { $bad.Add("CLAVE_PRIVADA: $rel") }
  }
}
$staged = @(& git -C $Proyecto diff --cached --name-only)
$lines = @('ORQELITH - PREPUBLICACION (NO REALIZA PUSH NI MODIFICA GIT)',
          "Raiz: $Proyecto", "Total candidatos (tracked + untracked no ignorados): $($all.Count)",
          "Archivos ya preparados (staged): $($staged.Count)",
          '', '=== CANDIDATOS EXACTOS ===') + $all + @('', '=== ALERTAS ===') + $bad
$lines | Out-File -LiteralPath $Informe -Encoding utf8
Write-Host "Informe guardado en: $Informe"
Write-Host "Candidatos: $($all.Count); alertas: $($bad.Count); staged: $($staged.Count)"
if ($bad.Count -gt 0) {
 Write-Warning 'Hay alertas; NO publiques. Consulta el informe sin compartir secretos.'
 exit 2
}
Write-Host 'Sin alertas de patrones conocidos. TODAVIA requiere revisar el diff preparado y la procedencia legal.'
