param(
    [Parameter(Mandatory=$true)]
    [string]$InputVideo,

    [Parameter(Mandatory=$false)]
    [string]$OutputWav64 = "boxart_front.wav64",

    [Parameter(Mandatory=$false)]
    [int]$SampleRate = 32000,

    [Parameter(Mandatory=$false)]
    [ValidateSet(1, 2)]
    [int]$Channels = 2,

    [Parameter(Mandatory=$false)]
    [switch]$AllowRawFallback
)

$ErrorActionPreference = "Stop"

function Write-Int32BE {
    param(
        [System.IO.BinaryWriter]$Writer,
        [int]$Value
    )

    $Writer.Write([byte](($Value -shr 24) -band 0xff))
    $Writer.Write([byte](($Value -shr 16) -band 0xff))
    $Writer.Write([byte](($Value -shr 8) -band 0xff))
    $Writer.Write([byte]($Value -band 0xff))
}

function Write-Wav64RawV6 {
    param(
        [string]$RawPath,
        [string]$OutputPath,
        [int]$Frequency,
        [int]$Channels,
        [int]$Bits
    )

    $rawInfo = Get-Item $RawPath
    $bytesPerSampleFrame = $Channels * ($Bits / 8)
    if (($rawInfo.Length % $bytesPerSampleFrame) -ne 0) {
        throw "Raw audio size is not aligned to sample frames"
    }

    $sampleFrames = [int]($rawInfo.Length / $bytesPerSampleFrame)

    $outStream = [System.IO.File]::Create($OutputPath)
    try {
        $writer = New-Object System.IO.BinaryWriter($outStream)
        $writer.Write([byte[]][char[]]"WV64")
        $writer.Write([byte]6)          # Current libdragon WAV64 version.
        $writer.Write([byte]0)          # RAW format.
        $writer.Write([byte]$Channels)
        $writer.Write([byte]$Bits)
        Write-Int32BE $writer $Frequency
        Write-Int32BE $writer $sampleFrames
        Write-Int32BE $writer 0         # loop_len
        Write-Int32BE $writer 28        # start_offset, sizeof(wav64_header_t)
        Write-Int32BE $writer 0         # state_size

        $rawStream = [System.IO.File]::OpenRead($RawPath)
        try {
            $rawStream.CopyTo($outStream)
        } finally {
            $rawStream.Dispose()
        }
    } finally {
        $outStream.Dispose()
    }
}

function Find-FFmpeg {
    $bundled = Join-Path $PSScriptRoot "bin\ffmpeg.exe"
    if (Test-Path $bundled) {
        return $bundled
    }

    $cmd = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }

    $candidates = @()
    if ($env:LOCALAPPDATA) {
        $candidates += Join-Path $env:LOCALAPPDATA "Microsoft\WinGet\Links\ffmpeg.exe"
        $candidates += Join-Path $env:LOCALAPPDATA "JDownloader 2\tools\Windows\ffmpeg\x64\ffmpeg.exe"
        $candidates += Join-Path $env:LOCALAPPDATA "Programs\Stremio\ffmpeg.exe"

        $wingetPackages = Join-Path $env:LOCALAPPDATA "Microsoft\WinGet\Packages"
        if (Test-Path $wingetPackages) {
            $candidates += Get-ChildItem -Path $wingetPackages -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue |
                Select-Object -ExpandProperty FullName
        }
    }

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path $candidate)) {
            return $candidate
        }
    }

    throw "ffmpeg was not found"
}

function Find-AudioConv64 {
    $bundled = Join-Path $PSScriptRoot "bin\audioconv64.exe"
    if (Test-Path $bundled) {
        return $bundled
    }

    $cmd = Get-Command audioconv64 -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }

    return $null
}

$inputPath = (Resolve-Path $InputVideo).Path
$outputPath = if ([System.IO.Path]::IsPathRooted($OutputWav64)) {
    $OutputWav64
} else {
    Join-Path (Get-Location) $OutputWav64
}

$tempWav = Join-Path ([System.IO.Path]::GetTempPath()) ("boxart_audio_{0}.wav" -f ([System.Guid]::NewGuid().ToString("N")))
$tempRaw = Join-Path ([System.IO.Path]::GetTempPath()) ("boxart_audio_{0}.s16be" -f ([System.Guid]::NewGuid().ToString("N")))

try {
    $ffmpeg = Find-FFmpeg
    & $ffmpeg -hide_banner -loglevel error -y -i $inputPath -vn -ac $Channels -ar $SampleRate -sample_fmt s16 $tempWav

    $audioConv64 = Find-AudioConv64
    if ($audioConv64) {
        $tempOutDir = Join-Path ([System.IO.Path]::GetTempPath()) ("boxart_audio_out_{0}" -f ([System.Guid]::NewGuid().ToString("N")))
        New-Item -ItemType Directory -Force -Path $tempOutDir | Out-Null
        try {
            $tempWavDir = Split-Path -Parent $tempWav
            $tempWavName = Split-Path -Leaf $tempWav
            Push-Location $tempWavDir
            try {
                & $audioConv64 --wav-compress 1 -o $tempOutDir $tempWavName
            } finally {
                Pop-Location
            }

            $generated = Join-Path $tempOutDir ([System.IO.Path]::GetFileNameWithoutExtension($tempWav) + ".wav64")
            if (!(Test-Path $generated)) {
                throw "audioconv64 did not create the expected .wav64 file"
            }
            Copy-Item -LiteralPath $generated -Destination $outputPath -Force
        } finally {
            if (Test-Path $tempOutDir) {
                Remove-Item $tempOutDir -Recurse -Force
            }
        }
    } else {
        $container = docker ps --filter "label=devcontainer.local_folder" --format "{{.ID}}" 2>$null | Select-Object -First 1
        if ($container) {
        $containerTemp = "/tmp/" + [System.IO.Path]::GetFileName($tempWav)
        $containerOutput = "/tmp/" + [System.IO.Path]::GetFileNameWithoutExtension($tempWav) + ".wav64"
        docker cp $tempWav "${container}:$containerTemp" | Out-Null
        docker exec $container sh -lc "/opt/libdragon/bin/audioconv64 --wav-compress 1 -o /tmp '$containerTemp'"
        docker cp "${container}:$containerOutput" $outputPath | Out-Null
        docker exec $container sh -lc "rm -f '$containerTemp' '$containerOutput'" | Out-Null
        } elseif ($AllowRawFallback) {
            Write-Warning "audioconv64 nao encontrado. Gerando WAV64 RAW; no N64, prefira VADPCM para evitar engasgos."
            & $ffmpeg -hide_banner -loglevel error -y -i $inputPath -vn -ac 1 -ar 22050 -af "volume=0.85" -f s16be $tempRaw
            Write-Wav64RawV6 $tempRaw $outputPath 22050 1 16
        } else {
            throw "audioconv64 nao encontrado. O pacote portatil deve conter tools\bin\audioconv64.exe."
        }
    }

    Write-Host "Wrote $outputPath"
} finally {
    if (Test-Path $tempWav) {
        Remove-Item $tempWav
    }
    if (Test-Path $tempRaw) {
        Remove-Item $tempRaw
    }
}
