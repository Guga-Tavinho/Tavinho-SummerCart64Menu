param(
    [Parameter(Mandatory=$true)]
    [string]$ConvertedDir,

    [Parameter(Mandatory=$true)]
    [string]$RomDir,

    [Parameter(Mandatory=$true)]
    [string]$OutputMetadataDir,

    [Parameter(Mandatory=$false)]
    [string]$VideoSuffix = "-video",

    [Parameter(Mandatory=$false)]
    [string]$MediaBaseName = "boxart_front",

    [Parameter(Mandatory=$false)]
    [switch]$Recurse,

    [Parameter(Mandatory=$false)]
    [switch]$SkipExisting,

    [Parameter(Mandatory=$false)]
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

$convertedRoot = (Resolve-Path $ConvertedDir).Path
$romRoot = (Resolve-Path $RomDir).Path
if (!(Test-Path $OutputMetadataDir)) {
    New-Item -ItemType Directory -Force -Path $OutputMetadataDir | Out-Null
}
$metadataRoot = (Resolve-Path $OutputMetadataDir).Path

function Normalize-Name {
    param([string]$Name)

    $normalized = $Name
    if ($VideoSuffix -and $normalized.EndsWith($VideoSuffix, [System.StringComparison]::OrdinalIgnoreCase)) {
        $normalized = $normalized.Substring(0, $normalized.Length - $VideoSuffix.Length)
    }
    return $normalized.Trim().ToLowerInvariant()
}

function Get-N64GameCode {
    param([string]$Path)

    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -lt 64) {
        throw "ROM is too small"
    }

    $magic = "{0:X2}{1:X2}{2:X2}{3:X2}" -f $bytes[0], $bytes[1], $bytes[2], $bytes[3]

    switch ($magic) {
        "80371240" {
            # Big-endian .z64
        }
        "37804012" {
            # Byte-swapped .v64: swap each 16-bit pair.
            for ($i = 0; $i -lt 64; $i += 2) {
                $tmp = $bytes[$i]
                $bytes[$i] = $bytes[$i + 1]
                $bytes[$i + 1] = $tmp
            }
        }
        "40123780" {
            # Little-endian .n64: reverse each 32-bit word.
            for ($i = 0; $i -lt 64; $i += 4) {
                $tmp0 = $bytes[$i]
                $tmp1 = $bytes[$i + 1]
                $bytes[$i] = $bytes[$i + 3]
                $bytes[$i + 1] = $bytes[$i + 2]
                $bytes[$i + 2] = $tmp1
                $bytes[$i + 3] = $tmp0
            }
        }
        "80270740" {
            # 64DD IPL-style big-endian header.
        }
        default {
            throw "Unknown N64 ROM byte order magic $magic"
        }
    }

    $code = [System.Text.Encoding]::ASCII.GetString($bytes, 0x3B, 4)
    if ($code -notmatch '^[ -~]{4}$') {
        throw "Invalid game code '$code'"
    }

    return $code
}

function Get-MetadataPath {
    param(
        [string]$GameCode,
        [string]$Extension
    )

    $dir = Join-Path $metadataRoot $GameCode[0]
    $dir = Join-Path $dir $GameCode[1]
    $dir = Join-Path $dir $GameCode[2]
    $dir = Join-Path $dir $GameCode[3]
    return Join-Path $dir "$MediaBaseName$Extension"
}

$romFiles = Get-ChildItem -Path $romRoot -File -Include *.z64,*.v64,*.n64 -Recurse
$romMap = @{}
$romErrors = @()

foreach ($rom in $romFiles) {
    $key = Normalize-Name ([System.IO.Path]::GetFileNameWithoutExtension($rom.Name))
    try {
        $code = Get-N64GameCode $rom.FullName
        if (!$romMap.ContainsKey($key)) {
            $romMap[$key] = [PSCustomObject]@{
                Code = $code
                Path = $rom.FullName
            }
        }
    } catch {
        $romErrors += [PSCustomObject]@{
            File = $rom.FullName
            Error = $_.Exception.Message
        }
    }
}

$convertedFiles = if ($Recurse) {
    Get-ChildItem -Path $convertedRoot -File -Include *.bmv,*.wav64 -Recurse
} else {
    Get-ChildItem -Path $convertedRoot -File -Include *.bmv,*.wav64
}

$copied = 0
$skipped = 0
$missing = @()

foreach ($file in $convertedFiles) {
    $base = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)
    $key = Normalize-Name $base
    $ext = $file.Extension.ToLowerInvariant()

    if (!$romMap.ContainsKey($key)) {
        $missing += $file.FullName
        continue
    }

    $gameCode = $romMap[$key].Code
    $target = Get-MetadataPath $gameCode $ext
    $targetDir = Split-Path $target -Parent

    if ($SkipExisting -and (Test-Path $target)) {
        Write-Host "Skip existing: $target"
        $skipped++
        continue
    }

    Write-Host "$($file.Name) -> $gameCode -> $target"

    if (!$DryRun) {
        New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $target -Force
    }
    $copied++
}

Write-Host ""
Write-Host "Copied: $copied"
Write-Host "Skipped: $skipped"
Write-Host "Missing ROM match: $($missing.Count)"
Write-Host "ROM read errors: $($romErrors.Count)"

if ($missing.Count -gt 0) {
    $missingReport = Join-Path $metadataRoot "_missing_video_matches.txt"
    $missing | Set-Content -Path $missingReport
    Write-Host "Missing match report: $missingReport"
}

if ($romErrors.Count -gt 0) {
    $romErrorReport = Join-Path $metadataRoot "_rom_read_errors.csv"
    $romErrors | Export-Csv -NoTypeInformation -Path $romErrorReport
    Write-Host "ROM error report: $romErrorReport"
}

Write-Host "Output metadata: $metadataRoot"
