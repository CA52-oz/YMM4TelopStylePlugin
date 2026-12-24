param(
    [string]$YmmDirectory = 'C:\tools\YukkuriMovieMaker_Dev'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$ymm = (Resolve-Path -LiteralPath $YmmDirectory).Path.TrimEnd('\') + '\'
$project = Join-Path $root 'TelopStyle.csproj'
& dotnet build $project -c Release "-p:YMM4DirPath=$ymm"
if ($LASTEXITCODE -ne 0) { throw 'Release ビルドに失敗しました。' }

$main = Join-Path $root 'bin/Release/net11.0-windows10.0.19041.0/テロップスタイル.dll'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$archive = Join-Path $dist 'テロップスタイル.zip'
Compress-Archive -LiteralPath $main -DestinationPath $archive -Force
Write-Output "配布ファイルを作成しました $archive"