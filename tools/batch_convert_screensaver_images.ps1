param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$InputDirectory,

    [Parameter(Mandatory = $true, Position = 1)]
    [string]$OutputDirectory,

    [string]$Pattern = "*.png;*.jpg;*.jpeg;*.bmp;*.webp",

    [switch]$Recurse
)

$ErrorActionPreference = "Stop"

$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$converter = Join-Path $scriptDirectory "image_to_scimg.py"

if (!(Test-Path -LiteralPath $converter)) {
    throw "Conversor nao encontrado: $converter"
}

if (!(Test-Path -LiteralPath $InputDirectory)) {
    throw "Pasta de entrada nao encontrada: $InputDirectory"
}

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$patterns = $Pattern.Split(";") | ForEach-Object { $_.Trim() } | Where-Object { $_ }
$files = foreach ($item in $patterns) {
    Get-ChildItem -LiteralPath $InputDirectory -Filter $item -File -Recurse:$Recurse
}

$files = $files | Sort-Object FullName -Unique

if (!$files) {
    Write-Host "Nenhuma imagem encontrada em: $InputDirectory"
    exit 0
}

$total = @($files).Count
$index = 0

foreach ($file in $files) {
    $index++

    if ($Recurse) {
        $relative = [System.IO.Path]::GetRelativePath((Resolve-Path -LiteralPath $InputDirectory), $file.FullName)
        $relativeOutput = [System.IO.Path]::ChangeExtension($relative, ".scimg")
        $output = Join-Path $OutputDirectory $relativeOutput
    } else {
        $output = Join-Path $OutputDirectory ($file.BaseName + ".scimg")
    }

    $outputParent = Split-Path -Parent $output
    New-Item -ItemType Directory -Force -Path $outputParent | Out-Null

    Write-Host "[$index/$total] Convertendo: $($file.FullName)"
    python $converter $file.FullName $output
}

Write-Host ""
Write-Host "Concluido: $total imagem(ns) convertida(s)."
Write-Host "Saida: $OutputDirectory"
