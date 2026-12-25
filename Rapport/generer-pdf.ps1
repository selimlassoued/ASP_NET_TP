# Convertit compte-rendu.html en compte-rendu.pdf avec Microsoft Edge.
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$html = ([Uri](Join-Path $PSScriptRoot 'compte-rendu.html')).AbsoluteUri
$pdf = Join-Path $PSScriptRoot 'compte-rendu.pdf'
$profil = Join-Path $env:TEMP 'edge-rapport'

$arguments = "--headless=new --disable-gpu --no-first-run --user-data-dir=`"$profil`" --no-pdf-header-footer --print-to-pdf=`"$pdf`" `"$html`""
Start-Process $edge -ArgumentList $arguments -Wait
Get-Item $pdf | Select-Object Name, Length, LastWriteTime
