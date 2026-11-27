<#
  Cobertura de toda la aplicación (constitución General 8.6): solo líneas ejecutables, con la medida
  común de Mobile/Shared/cobertura-app.py.

  El banco (tests/ScreenShare.Tests) se mide con coverlet.console, no con el colector: así cuenta
  también el programa de prueba que lanzan las pruebas de integración (sOCScreenShareToneApp).
  -Integracion activa SOC_SCS_INTEGRATION=1: graba la pantalla unos segundos y emite tonos suaves.
  -Interfaz suma las pruebas de FlaUI sobre sOCScreenShare.exe; sacan ventanas: solo con el equipo libre.

  Uso:  .\tools\cobertura.ps1 [-Integracion] [-Interfaz]
#>
param([switch]$Integracion, [switch]$Interfaz)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $out = Join-Path $root 'cobertura'
    New-Item -ItemType Directory -Force $out | Out-Null
    dotnet tool restore | Out-Null
    dotnet build ScreenShare.slnx -m:1 -nodeReuse:false -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw 'no compila' }

    $bin = 'bin\Debug\net10.0-windows10.0.22621.0'
    $bench = Join-Path $out 'banco.cobertura.xml'
    if ($Integracion) { $env:SOC_SCS_INTEGRATION = '1' }
    try {
        dotnet coverlet "tests\ScreenShare.Tests\$bin\ScreenShare.Tests.dll" --target dotnet `
            --targetargs "test tests\ScreenShare.Tests --no-build" `
            --include-directory 'tests\ScreenShare.ToneApp\bin\Debug\net10.0-windows' `
            --exclude '[ScreenShare.Tests]*' --exclude '[NAudio*]*' --format cobertura --output $bench
    }
    finally {
        if ($Integracion) { $env:SOC_SCS_INTEGRATION = $null }
    }
    $reports = @('--report', $bench, '--defines', '')

    if ($Interfaz) {
        $ui = Join-Path $out 'interfaz.cobertura.xml'
        dotnet coverlet 'tests\ScreenShare.UITests\bin\Debug\net10.0-windows\ScreenShare.UITests.dll' --target dotnet `
            --targetargs "test tests\ScreenShare.UITests --no-build" `
            --include-directory "src\ScreenShare.App\$bin" `
            --exclude '[ScreenShare.UITests]*' --exclude '[FlaUI*]*' --exclude '[NAudio*]*' --format cobertura --output $ui
        $reports += @('--report', $ui, '--defines', '')
    }

    dotnet tool run reportgenerator "-reports:$bench" "-targetdir:$out" -reporttypes:TextSummary | Out-Null
    python (Join-Path $root '..\..\Mobile\Shared\cobertura-app.py') --app $root @reports
}
finally {
    Pop-Location
}
