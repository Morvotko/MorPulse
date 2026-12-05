$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

function Resolve-Dotnet10 {
    $candidates = @()
    $pathDotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($pathDotnet) { $candidates += $pathDotnet.Source }
    $localSdk = Join-Path $env:LOCALAPPDATA 'MorPulse-sdk\dotnet\dotnet.exe'
    if (Test-Path $localSdk) { $candidates += $localSdk }

    foreach ($exe in $candidates) {
        $sdks = & $exe --list-sdks 2>$null
        if ($sdks -match '10\.0\.') {
            return $exe
        }
    }
    throw '.NET 10.0 SDK bulunamadı.'
}

$dotnet = Resolve-Dotnet10
$env:DOTNET_ROOT = Split-Path -Parent $dotnet
Write-Host "Kullanılan SDK: $dotnet"

Write-Host '1/4 Birim testleri çalıştırılıyor...'
& $dotnet test Tests/MorPulse.Tests.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Testler başarısız oldu ($LASTEXITCODE)." }

Write-Host '2/4 Tek dosya Release paketi yayınlanıyor...'
if (Test-Path 'dist') { Remove-Item 'dist' -Recurse -Force }
& $dotnet publish Kaynak/MorPulse.csproj -c Release -o dist
if ($LASTEXITCODE -ne 0) { throw "Publish başarısız oldu ($LASTEXITCODE)." }

$distFiles = Get-ChildItem 'dist' -File
if ($distFiles.Count -ne 1 -or $distFiles[0].Name -ne 'MorPulse.exe') {
    $names = ($distFiles | Select-Object -ExpandProperty Name) -join ', '
    throw "dist/ içinde yalnızca MorPulse.exe bekleniyordu, bulunanlar: $names"
}

Write-Host '3/4 MorPulse.exe kök dizine kopyalanıyor...'
Copy-Item 'dist\MorPulse.exe' 'MorPulse.exe' -Force

Write-Host '4/4 Geçici derleme klasörleri temizleniyor...'
foreach ($dir in @('dist', 'Kaynak\bin', 'Kaynak\obj', 'Tests\bin', 'Tests\obj')) {
    if (Test-Path $dir) {
        Remove-Item $dir -Recurse -Force
    }
}

$exeSizeMb = [Math]::Round((Get-Item 'MorPulse.exe').Length / 1MB, 1)
Write-Host "Tamamlandı: MorPulse.exe ($exeSizeMb MB)"
