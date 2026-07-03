param(
    [Parameter(Mandatory=$true, Position=0)]
    [string]$RomPath,

    [Parameter(Mandatory=$false)]
    [string]$MetadataRoot = "F:\menu\metadata",

    [Parameter(Mandatory=$false)]
    [string]$MediaBaseName = "boxart_front"
)

$ErrorActionPreference = "Stop"

function Convert-ToSafeHomebrewName {
    param([string]$Title)

    $safe = $Title.Trim()
    $safe = $safe -replace '[\\/:*?"<>|]', "_"
    $safe = $safe.Trim()

    if ([string]::IsNullOrWhiteSpace($safe)) {
        return "unknown"
    }

    return $safe
}

function Join-PathText {
    param(
        [Parameter(Mandatory=$true)]
        [string]$Base,

        [Parameter(Mandatory=$true)]
        [string]$Child
    )

    if ($Base.EndsWith("\") -or $Base.EndsWith("/")) {
        return "$Base$Child"
    }

    return "$Base\$Child"
}

function Get-N64HeaderInfo {
    param([string]$Path)

    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -lt 64) {
        throw "ROM muito pequena para conter um header de N64."
    }

    $magic = "{0:X2}{1:X2}{2:X2}{3:X2}" -f $bytes[0], $bytes[1], $bytes[2], $bytes[3]
    $byteOrder = ""

    switch ($magic) {
        "80371240" {
            $byteOrder = "Big-endian (.z64)"
        }
        "37804012" {
            $byteOrder = "Byte-swapped (.v64)"
            for ($i = 0; $i -lt 64; $i += 2) {
                $tmp = $bytes[$i]
                $bytes[$i] = $bytes[$i + 1]
                $bytes[$i + 1] = $tmp
            }
        }
        "40123780" {
            $byteOrder = "Little-endian (.n64)"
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
            $byteOrder = "64DD IPL/header big-endian"
        }
        default {
            throw "Magic desconhecido: $magic. O arquivo nao parece ser uma ROM N64 valida."
        }
    }

    $title = [System.Text.Encoding]::ASCII.GetString($bytes, 0x20, 20).Trim()
    $gameCode = [System.Text.Encoding]::ASCII.GetString($bytes, 0x3B, 4)

    if ($gameCode -notmatch '^[ -~]{4}$') {
        throw "Codigo interno invalido: '$gameCode'."
    }

    return [PSCustomObject]@{
        Title = $title
        GameCode = $gameCode
        ByteOrder = $byteOrder
        Magic = $magic
    }
}

$resolvedRom = (Resolve-Path -LiteralPath $RomPath).Path
$info = Get-N64HeaderInfo $resolvedRom

$isHomebrew = $info.GameCode.Length -eq 4 -and $info.GameCode[1] -eq 'E' -and $info.GameCode[2] -eq 'D'

if ($isHomebrew) {
    $metadataRelativeDir = Join-PathText "menu\metadata\homebrew" (Convert-ToSafeHomebrewName $info.Title)
    $metadataTargetDir = Join-PathText (Join-PathText $MetadataRoot "homebrew") (Convert-ToSafeHomebrewName $info.Title)
} else {
    $metadataRelativeDir = Join-PathText "menu\metadata" $info.GameCode[0]
    $metadataRelativeDir = Join-PathText $metadataRelativeDir $info.GameCode[1]
    $metadataRelativeDir = Join-PathText $metadataRelativeDir $info.GameCode[2]
    $metadataRelativeDir = Join-PathText $metadataRelativeDir $info.GameCode[3]

    $metadataTargetDir = Join-PathText $MetadataRoot $info.GameCode[0]
    $metadataTargetDir = Join-PathText $metadataTargetDir $info.GameCode[1]
    $metadataTargetDir = Join-PathText $metadataTargetDir $info.GameCode[2]
    $metadataTargetDir = Join-PathText $metadataTargetDir $info.GameCode[3]
}

Write-Host "ROM: $resolvedRom"
Write-Host "Titulo no header: $($info.Title)"
Write-Host "Codigo interno: $($info.GameCode)"
Write-Host "Formato detectado: $($info.ByteOrder)"
Write-Host "Magic: $($info.Magic)"
Write-Host ""

if ($isHomebrew) {
    Write-Host "Tipo: homebrew detectado pelo codigo interno (*ED*)"
} else {
    Write-Host "Tipo: ROM comercial/padrao"
}

Write-Host ""
Write-Host "Diretorio relativo no SD:"
Write-Host "  $metadataRelativeDir"
Write-Host ""
Write-Host "Diretorio no seu cartao/menu:"
Write-Host "  $metadataTargetDir"
Write-Host ""
Write-Host "Exemplos de arquivos esperados:"
Write-Host "  $(Join-PathText $metadataTargetDir "$MediaBaseName.bmv")"
Write-Host "  $(Join-PathText $metadataTargetDir "$MediaBaseName.wav64")"
Write-Host "  $(Join-PathText $metadataTargetDir "$MediaBaseName.png")"
Write-Host "  $(Join-PathText $metadataTargetDir "metadata.ini")"
