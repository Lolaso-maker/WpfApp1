param([int]$Segundos = 300)
# Captura la ventana de GameStation cada segundo durante las pruebas de voz (TC 01-03)
$fin = (Get-Date).AddSeconds($Segundos); $i = 0
while ((Get-Date) -lt $fin) {
  $i++
  try { & (Join-Path $PSScriptRoot "capturar.ps1") -Nombre ("voz\f{0:D4}" -f $i) -Titulo "Game Launcher" | Out-Null } catch {}
  Start-Sleep -Milliseconds 1000
}
