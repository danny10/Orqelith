#Requires -Version 5.1
# Dot-source only. Secrets are read into a child process, never added to its command line.
function Get-TramavirelJwtDirectory([string]$Root) {
    if ((Split-Path -Leaf ([IO.Path]::GetFullPath($Root))) -cne 'Orqelith_Validacion' -or
        -not (Test-Path -LiteralPath (Join-Path $Root 'Orqelith.sln') -PathType Leaf)) {
        throw 'Configuracion RSA reservada para Orqelith_Validacion.'
    }
    if (-not $env:LOCALAPPDATA) { throw 'LOCALAPPDATA no disponible.' }
    return (Join-Path $env:LOCALAPPDATA 'Orqelith\JwtKeysValidacion')
}
function Assert-TramavirelJwtKid([string]$Kid) {
    if ($Kid -cnotmatch '^[a-z0-9-]{1,64}$') { throw 'kid invalido. Use letras minusculas, numeros y guiones.' }
}
function Read-TramavirelJwtPublic([string]$Directory, [string]$Kid) {
    Assert-TramavirelJwtKid $Kid
    $file = Join-Path $Directory ($Kid + '.public.json')
    $entry = Get-Content -LiteralPath $file -Raw -ErrorAction Stop | ConvertFrom-Json
    if ($entry.Kid -cne $Kid -or -not $entry.PublicKey) { throw 'Perfil publico RSA invalido.' }
    return [string]$entry.PublicKey
}
function Read-TramavirelProtectedValue([string]$Path) {
    $secure = ConvertTo-SecureString -String (Get-Content -LiteralPath $Path -Raw -ErrorAction Stop).Trim() -ErrorAction Stop
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr); $secure.Dispose() }
}
function Assert-TramavirelJwtSelection([string]$Root, [string]$Mode, [string]$Kid, [string[]]$AcceptedKids, [string]$LegacyUntilUtc) {
    if ($Mode -ceq 'Existing') { return }
    if ($Mode -cnotin @('Prepare','Transition','Final')) { throw 'Modo JWT no permitido.' }
    Assert-TramavirelJwtKid $Kid
    if ($AcceptedKids.Count -eq 0 -or $AcceptedKids -cnotcontains $Kid) { throw 'El kid activo debe estar en la lista aceptada.' }
    if (($AcceptedKids | Sort-Object -Unique).Count -ne $AcceptedKids.Count) { throw 'kid duplicado.' }
    $dir = Get-TramavirelJwtDirectory $Root
    foreach ($accepted in $AcceptedKids) { $null = Read-TramavirelJwtPublic $dir $accepted }
    if ($Mode -cne 'Prepare') {
        if (-not (Test-Path -LiteralPath (Join-Path $dir ($Kid + '.private.dpapi')) -PathType Leaf) -or
            -not (Test-Path -LiteralPath (Join-Path $dir 'refresh.dpapi') -PathType Leaf)) { throw 'Falta material privado de Auth.' }
    }
    if ($Mode -cne 'Final') {
        if ($LegacyUntilUtc -cnotmatch '^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d{1,7})?Z$') { throw 'Fecha limite UTC obligatoria (ISO 8601 con Z).' }
        $deadline = [DateTimeOffset]::Parse($LegacyUntilUtc, [Globalization.CultureInfo]::InvariantCulture)
        if ($deadline -le [DateTimeOffset]::UtcNow.AddMinutes(16)) { throw 'Reserve mas de 16 minutos para el cambio y la vigencia de los tokens anteriores.' }
        if ($deadline -gt [DateTimeOffset]::UtcNow.AddHours(1)) { throw 'La ventana de coexistencia local no puede superar una hora.' }
    }
    # Refuse inherited RSA/refresh config instead of silently leaking it to other services.
    $conflict = @(Get-ChildItem Env: | Where-Object { $_.Name -match '^Jwt(__|:)(Rsa|RefreshDeliveryKey|AcceptLegacyUntilUtc|SigningAlgorithm)' })
    if ($conflict.Count -gt 0) { throw 'Hay variables JWT RSA heredadas. Use una terminal limpia; no se modificaron.' }
}
function Set-TramavirelJwtProcessConfiguration([string]$Root, [string]$Service, [string]$Mode, [string]$Kid, [string[]]$AcceptedKids, [string]$LegacyUntilUtc) {
    if ($Mode -ceq 'Existing') { return }
    if ($Service -cnotin @('OrqelithAuth','OrqelithClientes','OrqelithCobros')) { throw 'Servicio JWT no permitido.' }
    $dir = Get-TramavirelJwtDirectory $Root
    foreach ($accepted in $AcceptedKids) {
        $publicKey = Read-TramavirelJwtPublic $dir $accepted
        [Environment]::SetEnvironmentVariable(('Jwt__RsaPublicKeys__' + $accepted), $publicKey, 'Process')
    }
    if ($Mode -ceq 'Final') {
        # Override legacy settings in this child only. Do not rewrite shared User Secrets.
        $env:Jwt__Key = 'disabled'
        $env:Jwt__AcceptLegacyUntilUtc = '2000-01-01T00:00:00Z'
    } else { $env:Jwt__AcceptLegacyUntilUtc = $LegacyUntilUtc }
    if ($Service -ceq 'OrqelithAuth' -and $Mode -ceq 'Prepare') { $env:Jwt__SigningAlgorithm = 'HS256'; return }
    $env:Jwt__SigningAlgorithm = 'RS256'
    if ($Service -ceq 'OrqelithAuth') {
        $env:Jwt__RsaSigningKeyId = $Kid
        $env:Jwt__RsaPrivateKey = Read-TramavirelProtectedValue (Join-Path $dir ($Kid + '.private.dpapi'))
        $env:Jwt__RefreshDeliveryKey = Read-TramavirelProtectedValue (Join-Path $dir 'refresh.dpapi')
    }
}
function Clear-TramavirelJwtProcessConfiguration {
    Get-ChildItem Env: | Where-Object { $_.Name -match '^Jwt(__|:)(Rsa|RefreshDeliveryKey|AcceptLegacyUntilUtc|SigningAlgorithm|Key$)' } |
        ForEach-Object { [Environment]::SetEnvironmentVariable($_.Name, $null, 'Process') }
}
