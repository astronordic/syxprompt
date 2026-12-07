<#
.SYNOPSIS
    Compila o SyxPrompt em um único SyxPrompt.exe, sem instalar nada.

.DESCRIPTION
    Usa o compilador C# (csc.exe) do .NET Framework 4.x que já vem no Windows 10/11.
    Gera o ícone em assets\icon.ico se ele ainda não existir.

.EXAMPLE
    .\build.ps1          # compila para dist\SyxPrompt.exe
    .\build.ps1 -Run     # compila e abre
#>
param([switch]$Run)

$ErrorActionPreference = 'Stop'
$root   = $PSScriptRoot
$src    = Join-Path $root 'src'
$assets = Join-Path $root 'assets'
$dist   = Join-Path $root 'dist'
$icon   = Join-Path $assets 'icon.ico'
$out    = Join-Path $dist 'SyxPrompt.exe'

# ---------- compilador ----------
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path "$fw\csc.exe")) { $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe não encontrado. É preciso o .NET Framework 4.8 (vem no Windows 10/11)." }

# ---------- ícone ----------
function New-SyxIcon([string]$path) {
    Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
    $sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
    $pngs = foreach ($s in $sizes) {
        $dv = New-Object System.Windows.Media.DrawingVisual
        $dc = $dv.RenderOpen()
        $grad = New-Object System.Windows.Media.LinearGradientBrush(
            [System.Windows.Media.Color]::FromRgb(0xF2, 0x9A, 0x7A),
            [System.Windows.Media.Color]::FromRgb(0xB9, 0x50, 0x2F),
            (New-Object System.Windows.Point(0, 0)), (New-Object System.Windows.Point(1, 1)))
        $r = $s * 0.24
        $dc.DrawRoundedRectangle($grad, $null, (New-Object System.Windows.Rect(0, 0, $s, $s)), $r, $r)
        $tf = New-Object System.Windows.Media.Typeface('Segoe Fluent Icons, Segoe MDL2 Assets')
        $ft = New-Object System.Windows.Media.FormattedText([string][char]0xE945,
            [Globalization.CultureInfo]::InvariantCulture, 'LeftToRight', $tf, ($s * 0.52),
            [System.Windows.Media.Brushes]::White, 1.0)
        $dc.DrawText($ft, (New-Object System.Windows.Point((($s - $ft.Width) / 2), (($s - $ft.Height) / 2))))
        $dc.Close()
        $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($s, $s, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
        $bmp.Render($dv)
        $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
        $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
        $ms = New-Object IO.MemoryStream
        $enc.Save($ms)
        , @($s, $ms.ToArray())
    }
    $fs = [IO.File]::Create($path)
    $bw = New-Object IO.BinaryWriter($fs)
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$pngs.Count)
    $offset = 6 + 16 * $pngs.Count
    foreach ($p in $pngs) {
        $dim = if ($p[0] -ge 256) { 0 } else { $p[0] }
        $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32)
        $bw.Write([uint32]$p[1].Length); $bw.Write([uint32]$offset)
        $offset += $p[1].Length
    }
    foreach ($p in $pngs) { $bw.Write([byte[]]$p[1]) }
    $bw.Close()
}

New-Item -ItemType Directory -Force $assets, $dist | Out-Null
if (-not (Test-Path $icon)) {
    Write-Host 'Gerando icone...' -ForegroundColor DarkGray
    New-SyxIcon $icon
}

# ---------- compilação ----------
$refs = @(
    "$fw\WPF\PresentationFramework.dll",
    "$fw\WPF\PresentationCore.dll",
    "$fw\WPF\WindowsBase.dll",
    "$fw\System.Xaml.dll",
    "$fw\System.Web.Extensions.dll",
    "$fw\System.dll",
    "$fw\System.Core.dll",
    "$fw\System.Xml.dll"
) | ForEach-Object { "/reference:$_" }

$cscArgs = @(
    '/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/platform:anycpu',
    "/out:$out",
    "/win32icon:$icon",
    "/win32manifest:$(Join-Path $src 'app.manifest')",
    "/resource:$(Join-Path $src 'MainWindow.xaml'),SyxPrompt.MainWindow.xaml"
) + $refs + @((Join-Path $src 'SyxPrompt.cs'))

if (Get-Process SyxPrompt -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $out }) {
    throw "O SyxPrompt.exe está aberto. Feche o painel e rode o build de novo."
}

Write-Host 'Compilando...' -ForegroundColor DarkGray
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação (código $LASTEXITCODE)." }

$kb = [math]::Round((Get-Item $out).Length / 1KB)
Write-Host "OK  ->  $out  ($kb KB)" -ForegroundColor Green

if ($Run) { Start-Process $out }
