#Requires -Version 5.1
# Input checks mirror the Auth Identity options in Program.cs.
# Identity still validates the password and remains authoritative.
function Get-TramavirelBootstrapPasswordErrors([AllowEmptyString()][string]$Password) {
    if ([string]::IsNullOrWhiteSpace($Password) -or $Password.Length -lt 12) {
        'Debe tener al menos 12 caracteres.'
    }
    if ($Password -cnotmatch '[0-9]') { 'Debe incluir al menos un numero (0-9).' }
    if ($Password -cnotmatch '[a-z]') { 'Debe incluir al menos una minuscula (a-z).' }
    if ($Password -cnotmatch '[A-Z]') { 'Debe incluir al menos una mayuscula (A-Z).' }
    if ($Password -cnotmatch '[^A-Za-z0-9]') { 'Debe incluir al menos un caracter no alfanumerico, por ejemplo ! o #.' }
    $characters = [System.Collections.Generic.HashSet[char]]::new()
    foreach ($character in $Password.ToCharArray()) { [void]$characters.Add($character) }
    if ($characters.Count -lt 4) { 'Debe incluir al menos cuatro caracteres diferentes.' }
}

function Test-TramavirelBootstrapPasswordMatch([string]$Password, [string]$Confirmation) {
    [string]::Equals($Password, $Confirmation, [StringComparison]::Ordinal)
}

function Read-TramavirelHiddenInput([string]$Prompt) {
    $secure = Read-Host -AsSecureString $Prompt
    try {
        $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
        try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
        finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
    }
    finally { $secure.Dispose() }
}

function Read-TramavirelBootstrapPassword {
    Write-Host ''
    Write-Host 'Requisitos de la contrasena:' -ForegroundColor Cyan
    Write-Host '  12 caracteres o mas; 4 diferentes como minimo.'
    Write-Host '  Una mayuscula, una minuscula, un numero y un caracter especial.'
    Write-Host '  La contrasena no se muestra. Puedes cancelar con Ctrl+C.'
    while ($true) {
        $candidate = $null
        $confirmation = $null
        try {
            $candidate = Read-TramavirelHiddenInput 'Contrasena'
            $errors = @(Get-TramavirelBootstrapPasswordErrors $candidate)
            if ($errors.Count -gt 0) {
                Write-Host 'La contrasena no cumple los requisitos:' -ForegroundColor Yellow
                foreach ($message in $errors) { Write-Host "  - $message" -ForegroundColor Yellow }
                Write-Host 'Intentalo nuevamente. No se ha llamado al servicio.'
                continue
            }
            $confirmation = Read-TramavirelHiddenInput 'Confirma la contrasena'
            if (-not (Test-TramavirelBootstrapPasswordMatch $candidate $confirmation)) {
                Write-Host 'Las contrasenas no coinciden. Vuelve a introducirlas.' -ForegroundColor Yellow
                continue
            }
            Write-Host 'Contrasena validada y confirmada.' -ForegroundColor Green
            return $candidate
        }
        finally {
            $candidate = $null
            $confirmation = $null
        }
    }
}
