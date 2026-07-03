param(
    [Parameter(Mandatory=$true)]
    [string]$InputDir,

    [Parameter(Mandatory=$false)]
    [string]$OutputDir,

    [Parameter(Mandatory=$false)]
    [int]$Width = 320,

    [Parameter(Mandatory=$false)]
    [int]$Height = 240,

    [Parameter(Mandatory=$false)]
    [int]$Fps = 30,

    [Parameter(Mandatory=$false)]
    [int]$Seconds = 30,

    [Parameter(Mandatory=$false)]
    [int]$SampleRate = 32000,

    [Parameter(Mandatory=$false)]
    [string]$Pattern = "*.mp4",

    [Parameter(Mandatory=$false)]
    [switch]$Recurse,

    [Parameter(Mandatory=$false)]
    [switch]$NoAudio,

    [Parameter(Mandatory=$false)]
    [switch]$SkipExisting
)

$ErrorActionPreference = "Stop"

$toolsDir = $PSScriptRoot
$workspace = (Resolve-Path (Join-Path $toolsDir "..")).Path
$inputRoot = (Resolve-Path $InputDir).Path
$outputRoot = if ($OutputDir) {
    if (!(Test-Path $OutputDir)) {
        New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
    }
    (Resolve-Path $OutputDir).Path
} else {
    $inputRoot
}

$maxFrames = $Seconds * $Fps

function Invoke-BmvConverter {
    param(
        [string]$InputVideo,
        [string]$OutputBmv
    )

    $converterExe = Join-Path $toolsDir "video_to_bmv.exe"
    if (Test-Path $converterExe) {
        & $converterExe $InputVideo $OutputBmv --width $Width --height $Height --fps $Fps --max-frames $maxFrames
    } else {
        python (Join-Path $toolsDir "video_to_bmv.py") $InputVideo $OutputBmv --width $Width --height $Height --fps $Fps --max-frames $maxFrames
    }
}

function Get-RelativePath {
    param(
        [string]$Root,
        [string]$Path
    )

    $rootUri = [Uri]($Root.TrimEnd('\') + '\')
    $pathUri = [Uri]$Path
    return [Uri]::UnescapeDataString($rootUri.MakeRelativeUri($pathUri).ToString()).Replace('/', '\')
}

$files = if ($Recurse) {
    Get-ChildItem -Path $inputRoot -Filter $Pattern -File -Recurse
} else {
    Get-ChildItem -Path $inputRoot -Filter $Pattern -File
}

if (!$files) {
    Write-Host "No files found in $inputRoot matching $Pattern"
    exit 0
}

Write-Host "Converting $($files.Count) file(s)"
Write-Host "Video: ${Width}x${Height}, $Fps fps, $Seconds second(s), $maxFrames frame(s)"
if (!$NoAudio) {
    Write-Host "Audio: wav64, $SampleRate Hz"
}

$index = 0
foreach ($file in $files) {
    $index++
    $relative = Get-RelativePath $inputRoot $file.FullName
    $relativeDir = Split-Path $relative -Parent
    $baseName = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)
    $targetDir = if ($relativeDir) {
        Join-Path $outputRoot $relativeDir
    } else {
        $outputRoot
    }

    New-Item -ItemType Directory -Force -Path $targetDir | Out-Null

    $bmvPath = Join-Path $targetDir "$baseName.bmv"
    $wav64Path = Join-Path $targetDir "$baseName.wav64"

    Write-Host ""
    Write-Host "[$index/$($files.Count)] $relative"

    if ($SkipExisting -and (Test-Path $bmvPath)) {
        Write-Host "Skipping existing $bmvPath"
    } else {
        Invoke-BmvConverter $file.FullName $bmvPath
    }

    if (!$NoAudio) {
        if ($SkipExisting -and (Test-Path $wav64Path)) {
            Write-Host "Skipping existing $wav64Path"
        } else {
            powershell -ExecutionPolicy Bypass -File (Join-Path $toolsDir "video_audio_to_wav64.ps1") -InputVideo $file.FullName -OutputWav64 $wav64Path -SampleRate $SampleRate -Channels 2
        }
    }
}

Write-Host ""
Write-Host "Done. Output: $outputRoot"
