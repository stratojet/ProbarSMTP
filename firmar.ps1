# Firma ProbarSMTP.exe con el certificado "BENISOL S.L. (herramientas internas)"
# guardado en el almacen del usuario actual (Cert:\CurrentUser\My).
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $dir 'ProbarSMTP.exe'

$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object { $_.Subject -eq 'CN=BENISOL S.L. (herramientas internas)' -and $_.NotAfter -gt (Get-Date) } |
    Sort-Object NotAfter -Descending | Select-Object -First 1
if (-not $cert) { Write-Host "No se encuentra el certificado de firma en este usuario. El exe queda SIN firmar."; exit 1 }

# El sello de tiempo hace que la firma siga siendo valida aunque el certificado caduque.
$r = Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
if (-not $r.SignerCertificate) {
    Write-Host "Sello de tiempo no disponible, firmando sin el..."
    $r = Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256
}
if (-not $r.SignerCertificate) { Write-Host "ERROR al firmar: $($r.StatusMessage)"; exit 1 }
Write-Host "ProbarSMTP.exe firmado por $($cert.Subject)"
