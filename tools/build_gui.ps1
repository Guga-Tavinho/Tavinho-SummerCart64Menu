# Compila a interface gráfica do Multi Tools SummerCart64.
#
# Usa o csc.exe do .NET Framework 4 que já vem no Windows (não precisa instalar
# Visual Studio nem .NET SDK).
#
#   powershell -ExecutionPolicy Bypass -File tools\build_gui.ps1
#
# Gera:
#   tools\N64BoxartToolsGui.exe        app gráfico (precisa dos arquivos da pasta tools ao lado)
#   tools\MultiToolsSummerCart64Gui.exe executável único para distribuir (tudo embutido)
#
# Use -SkipStandalone para gerar só o app (mais rápido, para testar).

param(
    [switch]$SkipStandalone
)

$ErrorActionPreference = "Stop"
$toolsDir = $PSScriptRoot
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (!(Test-Path $csc)) {
    throw "csc.exe do .NET Framework 4 nao encontrado."
}

function Invoke-Csc {
    param([string[]]$Arguments)
    & $csc /nologo /optimize+ /codepage:65001 @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Falha ao compilar (csc saiu com $LASTEXITCODE)."
    }
}

$icon = Join-Path $toolsDir "app.ico"
$guiExe = Join-Path $toolsDir "N64BoxartToolsGui.exe"
Write-Host "Compilando $guiExe"
Invoke-Csc @(
    "/target:winexe",
    "/out:$guiExe",
    "/win32icon:$icon",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    "/r:System.Web.Extensions.dll",
    (Join-Path $toolsDir "MultiToolsSummerCart64Gui.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Library.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Online.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Firmware.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Lang.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Social.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Meta.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64MetaPage.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64OnlineMeta.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Gallery.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Checks.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64FirmwareOnline.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64Background.cs"),
    (Join-Path $toolsDir "MultiToolsSummerCart64SmallVideo.cs")
)

if ($SkipStandalone) {
    Write-Host "Pronto (sem executavel unico)."
    exit 0
}

# Mesmo conteúdo do payload do console, trocando o app pelo gráfico.
$payloadFiles = @(
    "N64BoxartToolsGui.exe",
    "video_to_bmv.exe",
    "video_to_bmv.py",
    "video_audio_to_wav64.ps1",
    "batch_convert_boxart_videos.ps1",
    "organize_converted_metadata.ps1",
    "show_rom_metadata_path.ps1",
    "COMO_DISTRIBUIR_MULTI_TOOLS.md",
    "bin\ffmpeg.exe",
    "bin\audioconv64.exe",
    "firmware\sc64menu.n64"
)

$buildDir = Join-Path (Split-Path $toolsDir -Parent) "build"
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null
$payload = Join-Path $buildDir "MultiToolsSummerCart64Gui.payload.zip"
if (Test-Path $payload) { Remove-Item $payload -Force }

Write-Host "Montando $payload"
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($payload, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in $payloadFiles) {
        $source = Join-Path $toolsDir $name
        if (!(Test-Path $source)) {
            throw "Arquivo do payload nao encontrado: $source"
        }
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $zip, $source, "tools\$name", [System.IO.Compression.CompressionLevel]::Optimal)
    }
}
finally {
    $zip.Dispose()
}

$standaloneExe = Join-Path $toolsDir "MultiToolsSummerCart64Gui.exe"
Write-Host "Compilando $standaloneExe"
Invoke-Csc @(
    "/target:winexe",
    "/define:GUI",
    "/out:$standaloneExe",
    "/win32icon:$icon",
    "/r:System.Windows.Forms.dll",
    "/r:System.IO.Compression.dll",
    "/r:System.IO.Compression.FileSystem.dll",
    "/resource:$payload,MultiToolsSummerCart64Gui.payload.zip",
    (Join-Path $toolsDir "MultiToolsSummerCart64Standalone.cs")
)

Write-Host ""
Write-Host "Pronto:"
Write-Host "  $guiExe"
Write-Host "  $standaloneExe"
