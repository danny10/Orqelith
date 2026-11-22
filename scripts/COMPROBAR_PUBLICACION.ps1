#Requires -Version 5.1
<#
  Conservative pre-publication review. It NEVER sends data and NEVER alters files.
  This is not an exhaustive secret scan and does not verify legal ownership.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$issues = New-Object System.Collections.Generic.List[string]
$ignoredNames = @('bin','obj','.git','.vs','.idea','.vscode','TestResults','backups','backup','node_modules')
$files = Get-ChildItem -LiteralPath $root -Recurse -File -Force | Where-Object {
    $relative = $_.FullName.Substring($root.Length).TrimStart('\','/')
    -not (($relative -split '[\\/]') | Where-Object { $ignoredNames -contains $_ })
}
foreach ($file in $files) {
    $rel = $file.FullName.Substring($root.Length).TrimStart('\','/')
    $leaf = $file.Name
    if ($leaf -match '^\.env(\.|$)' -and $leaf -ne '.env.example') { $issues.Add("ENV PRIVADO: $rel") }
    if ($leaf -match '^appsettings\.(Development|Production|Staging|Local)\.json$') { $issues.Add("CONFIG PRIVADA: $rel") }
    if ($leaf -match '\.(bak|mdf|ldf|pfx|p12|pem|key|publishsettings|user|suo|trx)$') { $issues.Add("ARCHIVO PRIVADO/BINARIO: $rel") }
    if ($rel -match '(?i)(^|[\\/])(?:logs?|respaldo|backup|backups)(?:[\\/]|$)') { $issues.Add("CARPETA SENSIBLE: $rel") }
    if ($leaf -eq 'appsettings.json') {
        try {
            $cfg = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
            if ($null -ne $cfg.ConnectionStrings) {
                foreach ($prop in $cfg.ConnectionStrings.PSObject.Properties) {
                    if (-not [string]::IsNullOrWhiteSpace([string]$prop.Value)) { $issues.Add("CONNECTION STRING NO VACIA: $rel") }
                }
            }
            if ($null -ne $cfg.Jwt -and -not [string]::IsNullOrWhiteSpace([string]$cfg.Jwt.Key)) { $issues.Add("JWT KEY NO VACIA: $rel") }
            if ($null -ne $cfg.Mail) {
                if ($null -ne $cfg.Mail.Smtp -and -not [string]::IsNullOrWhiteSpace([string]$cfg.Mail.Smtp.Password)) { $issues.Add("SMTP PASSWORD: $rel") }
                if (-not [string]::IsNullOrWhiteSpace([string]$cfg.Mail.Password)) { $issues.Add("LEGACY SMTP PASSWORD: $rel") }
            }
        }
        catch { $issues.Add("CONFIG JSON INVALIDA: $rel") }
    }
    if ($file.Extension -in @('.cs','.json','.xml','.config','.ps1','.yml','.yaml','.env')) {
        if ($file.Length -le 5MB) {
            $raw = [System.IO.File]::ReadAllText($file.FullName)
            if ($raw -match '-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----') { $issues.Add("PRIVATE KEY: $rel") }
            if ($raw -match 'gh[pousr]_[A-Za-z0-9]{30,}') { $issues.Add("POSSIBLE GITHUB TOKEN: $rel") }
            if ($raw -match 'AKIA[0-9A-Z]{16}') { $issues.Add("POSSIBLE AWS ACCESS KEY: $rel") }
        }
    }
}
if ($issues.Count -gt 0) {
    Write-Host 'REVISION BLOQUEADA: se detectaron riesgos.' -ForegroundColor Red
    $issues | Sort-Object -Unique | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
    Write-Host 'Corrige exclusivamente la COPIA para GitHub y vuelve a ejecutar. No publiques hasta revisar todo.'
    exit 1
}
Write-Host 'Sin coincidencias de alto riesgo detectadas por este control preliminar.' -ForegroundColor Green
Write-Host 'AUN DEBES revisar manualmente todo el repositorio y la autoria de cada archivo.' -ForegroundColor Yellow
